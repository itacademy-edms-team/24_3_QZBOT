import io
import asyncio
import json
import unittest
from unittest.mock import patch, AsyncMock

import pymupdf
from docx import Document
from fastapi.testclient import TestClient
import httpx

from main import app, extract, MAX_TEXT_BYTES, quote_tokens, verified_quote

DOCX = "application/vnd.openxmlformats-officedocument.wordprocessingml.document"


def make_docx(text):
    stream = io.BytesIO()
    doc = Document()
    doc.add_paragraph(text)
    doc.save(stream)
    return stream.getvalue()


class AnalysisTests(unittest.TestCase):
    def setUp(self):
        self.client = TestClient(app)

    def test_extract_docx(self):
        self.assertEqual(extract(make_docx("Синтетическое дело."), DOCX),
                         "Синтетическое дело.")

    def test_docx_preserves_words_across_formatting_runs(self):
        document = Document()
        paragraph = document.add_paragraph()
        paragraph.add_run("Синте")
        paragraph.add_run("тическое").bold = True
        paragraph.add_run(" дело.")
        stream = io.BytesIO()
        document.save(stream)
        self.assertEqual(extract(stream.getvalue(), DOCX), "Синтетическое дело.")

    def test_extract_pdf(self):
        with pymupdf.open() as pdf:
            pdf.new_page().insert_text((72, 72), "Synthetic case.")
            self.assertIn("Synthetic case.", extract(pdf.tobytes(), "application/pdf"))

    def test_invalid_inputs(self):
        for data, kind, expected in [
            (b"", DOCX, "Пустой файл"),
            (b"bad", DOCX, "повреждён"),
            (make_docx(""), DOCX, "Текст отсутствует"),
            (make_docx("x" * (MAX_TEXT_BYTES + 1)), DOCX, "лимит контекста"),
            (b"image", "image/png", "только PDF и DOCX"),
        ]:
            with self.subTest(expected=expected):
                response = self.client.post("/analysis", content=data,
                                            headers={"Content-Type": kind})
                self.assertIn(expected, response.json()["detail"])

    def test_quote_normalization(self):
        source = 'Сумма — «48 000 рублей».\nСрок: 20 ноября. Доля 1,5%.'
        tokens = quote_tokens(source)
        self.assertEqual(verified_quote(source, tokens, 'Сумма "48 000 рублей"'),
                         'Сумма — «48 000 рублей».')
        self.assertEqual(verified_quote(source, tokens, 'Срок   20\nноября'), 'Срок: 20 ноября.')
        for quote in ('45 000 рублей', '48 000 руб', 'Срок 25 ноября', 'Доля 15%', '...'):
            with self.subTest(quote=quote):
                self.assertIsNone(verified_quote(source, tokens, quote))

    def test_verified_quote(self):
        import json
        for quote, expected in [("Синтетическое дело.", 200), ("Выдуманная цитата", 200)]:
            result = dict(summary=dict(text="Описание дела", quote=quote),
                          facts=[dict(text="Подтверждённое сведение", quote="Синтетическое дело.")],
                          legislation=[], circumstances=[], contradictions=[],
                          missing=[], questions=[])
            response = httpx.Response(200, json={"message": {"content": json.dumps(result)}},
                                      request=httpx.Request("POST", "http://localhost"))
            with patch("main.httpx.AsyncClient.post", new=AsyncMock(return_value=response)):
                actual = self.client.post("/analysis", content=make_docx("Синтетическое дело."),
                                          headers={"Content-Type": DOCX})
            self.assertEqual(actual.status_code, expected, actual.text)
            self.assertEqual(actual.json()["omittedCount"], int(quote == "Выдуманная цитата"))
            self.assertEqual(len(actual.json()["facts"]), 1)
            if quote == "Выдуманная цитата":
                self.assertIsNone(actual.json()["summary"])


class QueueTests(unittest.IsolatedAsyncioTestCase):
    async def test_concurrent_requests_wait_instead_of_failing(self):
        active = 0
        peak = 0

        async def model_response(*args, **kwargs):
            nonlocal active, peak
            active += 1
            peak = max(peak, active)
            await asyncio.sleep(0.05)
            active -= 1
            result = dict(summary=dict(text="Описание", quote="Синтетическое дело."),
                          facts=[], legislation=[], circumstances=[], contradictions=[],
                          missing=[], questions=[])
            return httpx.Response(200, json={"message": {"content": json.dumps(result)}},
                                  request=httpx.Request("POST", "http://localhost"))

        transport = httpx.ASGITransport(app=app)
        async with httpx.AsyncClient(transport=transport, base_url="http://test") as client:
            # Patch only outbound model calls, preserving the ASGI request method.
            with patch("main.httpx.AsyncClient.post", side_effect=model_response):
                responses = await asyncio.gather(*[
                    client.request("POST", "/analysis", content=make_docx("Синтетическое дело."),
                                   headers={"Content-Type": DOCX}) for _ in range(2)
                ])
        self.assertEqual([response.status_code for response in responses], [200, 200])
        self.assertEqual(peak, 1)


if __name__ == "__main__":
    unittest.main()
