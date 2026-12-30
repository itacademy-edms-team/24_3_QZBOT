using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Backend.Application.Documents;

public sealed class AiAnalysisService(HttpClient client) : IAiAnalysisService
{
    private static readonly SemaphoreSlim Queue = new(1, 1);

    public async Task<AiAnalysis> AnalyzeAsync(Stream stream, string contentType, CancellationToken cancel)
    {
        await Queue.WaitAsync(cancel);
        try
        {
            return await SendAsync(stream, contentType, cancel);
        }
        finally
        {
            Queue.Release();
        }
    }

    private async Task<AiAnalysis> SendAsync(Stream stream, string contentType, CancellationToken cancel)
    {
        using var content = new StreamContent(stream);
        content.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        try
        {
            using var response = await client.PostAsync("analysis", content, cancel);
            if (!response.IsSuccessStatusCode)
            {
                var status = (int)response.StatusCode;
                string? detail = null;
                try
                {
                    using var errorBody = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancel));
                    if (errorBody.RootElement.TryGetProperty("detail", out var value) &&
                        value.ValueKind == JsonValueKind.String)
                        detail = value.GetString();
                }
                catch (JsonException)
                {
                    // Fall back to the local status message.
                }
                throw new AiAnalysisException(status switch
                {
                    413 or 415 or 422 or 503 or 504 => status,
                    _ => 502
                }, !string.IsNullOrWhiteSpace(detail) && status is 413 or 415 or 422 or 503 or 504 or 502
                    ? detail : status switch
                {
                    413 => "Файл превышает допустимый размер.",
                    415 => "Поддерживаются только PDF и DOCX.",
                    422 => "Документ пуст, повреждён, требует OCR или превышает контекст модели.",
                    503 => "Локальная модель недоступна или занята.",
                    504 => "Истекло время ожидания модели.",
                    _ => "Модель вернула некорректный результат."
                });
            }

            var result = await response.Content.ReadFromJsonAsync<AiAnalysis>(cancel);
            if (result is null || result.OmittedCount < 0 || (result.Summary is null && result.OmittedCount == 0) || result.Facts is null ||
                result.Legislation is null || result.Circumstances is null ||
                result.Contradictions is null || result.Missing is null || result.Questions is null ||
                (result.Summary is null ? Array.Empty<AiEvidence>() : new[] { result.Summary }).Concat(result.Facts).Concat(result.Legislation)
                    .Concat(result.Circumstances).Concat(result.Contradictions).Concat(result.Missing)
                    .Concat(result.Questions).Any(item => item is null ||
                        string.IsNullOrWhiteSpace(item.Text) || string.IsNullOrWhiteSpace(item.Quote)))
                throw new AiAnalysisException(502, "Модель вернула некорректный результат.");
            return result;
        }
        catch (OperationCanceledException) when (!cancel.IsCancellationRequested)
        {
            throw new AiAnalysisException(504, "Истекло время ожидания модели.");
        }
        catch (HttpRequestException)
        {
            throw new AiAnalysisException(503, "Локальный ИИ-сервис недоступен.");
        }
        catch (JsonException)
        {
            throw new AiAnalysisException(502, "Модель вернула некорректный результат.");
        }
    }
}
