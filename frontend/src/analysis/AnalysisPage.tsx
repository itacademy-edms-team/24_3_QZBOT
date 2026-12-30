import { useEffect, useState } from 'react'
import { csrfToken } from '../auth/api'
import { listDocuments, type DocumentItem } from '../documents/api'
import { listCases, type CourtCase } from '../cases/api'
import './analysis.css'

type Evidence = { text: string; quote: string }
type Analysis = {
  summary: Evidence | null
  omittedCount: number
  facts: Evidence[]
  legislation: Evidence[]
  circumstances: Evidence[]
  contradictions: Evidence[]
  missing: Evidence[]
  questions: Evidence[]
}
type CaseAnalysis = {
  documents: { documentId: string; fileName: string; result: Analysis | null; error: string | null }[]
}
type CaseProgress = { total: number; processed: number; successful: number; currentDocument: string | null }
type Entry = { id: string; createdAt: string; result: Analysis | CaseAnalysis }

const sections: [Exclude<keyof Analysis, 'summary' | 'omittedCount'>, string][] = [
  ['facts', 'Юридически значимые сведения'], ['legislation', 'Упомянутые статьи'],
  ['circumstances', 'Обстоятельства дела'], ['contradictions', 'Возможные противоречия'],
  ['missing', 'Отсутствующие сведения'], ['questions', 'Вопросы для проверки'],
]

function AnalysisResult({ result }: { result: Analysis }) {
  return <>
    {result.omittedCount > 0 && <p role="status" className="analysis-warning">
      Анализ неполный: исключено сведений с неподтверждёнными цитатами — {result.omittedCount}.
    </p>}
    <h3>Краткое содержание</h3>
    {result.summary ? <><p>{result.summary.text}</p><blockquote>{result.summary.quote}</blockquote></> :
      <p>Подтверждённое краткое содержание отсутствует.</p>}
    {sections.map(([key, title]) => <section key={key}><h3>{title}</h3>
      {result[key].length === 0 ? <p>Сведения отсутствуют.</p> :
        result[key].map((item, index) => <div key={index}><p>{item.text}</p>
          <blockquote>{item.quote}</blockquote></div>)}
    </section>)}
  </>
}

async function request(path: string, method = 'GET', signal?: AbortSignal): Promise<Response> {
  const headers = method === 'POST' ? { 'X-XSRF-TOKEN': await csrfToken() } : undefined
  const response = await fetch(path, { method, headers, signal, credentials: 'same-origin', cache: 'no-store' })
  if (!response.ok) {
    const body = await response.json().catch(() => null)
    throw new Error(response.status === 401 ? 'Сессия завершилась. Войдите снова.' :
      body?.error || 'Не удалось выполнить запрос анализа.')
  }
  return response
}

export default function AnalysisPage({ caseId }: { caseId?: string }) {
  const [documents, setDocuments] = useState<DocumentItem[]>([])
  const [cases, setCases] = useState<CourtCase[]>([])
  const [mode, setMode] = useState<'documents' | 'cases'>(caseId ? 'cases' : 'documents')
  const [id, setId] = useState(caseId || '')
  const [loading, setLoading] = useState(true)
  const [historyLoading, setHistoryLoading] = useState(Boolean(caseId))
  const [busy, setBusy] = useState(false)
  const [elapsed, setElapsed] = useState(0)
  const [runId, setRunId] = useState('')
  const [progress, setProgress] = useState<CaseProgress | null>(null)
  const [error, setError] = useState('')
  const [history, setHistory] = useState<Entry[]>([])
  const [selected, setSelected] = useState('')
  const result = history.find(entry => entry.id === selected)?.result
  const path = '/api/' + mode + '/' + id + '/analysis'

  useEffect(() => {
    let active = true
    Promise.all([listDocuments(), listCases()]).then(([items, courtCases]) => {
      if (active) {
        setDocuments(items.filter(item => /\.(pdf|docx)$/i.test(item.originalFileName)))
        setCases(courtCases)
      }
    }).catch((cause: Error) => { if (active) setError(cause.message) })
      .finally(() => { if (active) setLoading(false) })
    return () => { active = false }
  }, [])

  useEffect(() => {
    if (!id) return
    const controller = new AbortController()
    request(path, 'GET', controller.signal).then(response => response.json()).then((entries: Entry[]) => {
      if (!controller.signal.aborted) {
        setHistory(entries)
        setSelected(entries[0]?.id || '')
      }
    }).catch((cause: Error) => {
      if (!controller.signal.aborted) setError(cause.message)
    }).finally(() => { if (!controller.signal.aborted) setHistoryLoading(false) })
    return () => controller.abort()
  }, [id, path])

  useEffect(() => {
    if (!busy) return
    const started = Date.now()
    const timer = window.setInterval(() => setElapsed(Math.floor((Date.now() - started) / 1000)), 1000)
    return () => window.clearInterval(timer)
  }, [busy])

  useEffect(() => {
    if (!busy || mode !== 'cases' || !runId) return
    const controller = new AbortController()
    async function poll() {
      try {
        const response = await request(path + '/progress/' + runId, 'GET', controller.signal)
        if (response.status === 200 && !controller.signal.aborted) {
          const value: CaseProgress = await response.json()
          if (!controller.signal.aborted) setProgress(value)
        }
      } catch {
        // A temporary polling error must not interrupt analysis.
      }
    }
    void poll()
    const timer = window.setInterval(poll, 1000)
    return () => { controller.abort(); window.clearInterval(timer) }
  }, [busy, mode, path, runId])

  function changeTarget(nextId: string) {
    setId(nextId)
    setHistory([])
    setSelected('')
    setError('')
    setHistoryLoading(Boolean(nextId))
  }

  async function analyze(refresh: boolean) {
    setElapsed(0)
    setProgress(null)
    const nextRunId = crypto.randomUUID()
    setRunId(nextRunId)
    setBusy(true)
    setError('')
    try {
      const entry: Entry = await (await request(path + '?refresh=' + refresh + (mode === 'cases' ? '&runId=' + nextRunId : ''), 'POST')).json()
      setHistory(current => [entry, ...current.filter(item => item.id !== entry.id)])
      setSelected(entry.id)
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : 'Не удалось провести анализ.')
    } finally { setBusy(false) }
  }

  return <>
    <div className="heading"><div><div className="eyebrow">РАБОЧАЯ ОБЛАСТЬ</div>
      <h1>ИИ-анализ</h1><p>Локальный анализ документов и судебных дел. Выводы проверяет человек.</p></div></div>
    <div className="analysis-grid">
      <section className="panel"><div className="panel-head"><b>Объект анализа</b></div>
        <div className="analysis-content">
          <div className="analysis-target-fields">
            <div>
              <label htmlFor="analysis-mode">Тип анализа</label>
              <select id="analysis-mode" value={mode} disabled={busy}
                onChange={event => { setMode(event.target.value as 'documents' | 'cases'); changeTarget('') }}>
                <option value="documents">Отдельный документ</option>
                <option value="cases">Все документы судебного дела</option>
              </select>
            </div>
            <div>
              <label htmlFor="analysis-target">{mode === 'documents' ? 'Документ PDF или DOCX' : 'Судебное дело'}</label>
              <select id="analysis-target" value={id} disabled={loading || busy}
                onChange={event => changeTarget(event.target.value)}>
                <option value="">{loading ? 'Загрузка…' : 'Выберите объект анализа'}</option>
                {mode === 'documents' ? documents.map(item => <option key={item.id} value={item.id}>{item.originalFileName}</option>) :
                  cases.map(item => <option key={item.id} value={item.id}>{item.title}</option>)}
              </select>
            </div>
          </div>
          <div className="analysis-actions">
            <button className="primary" disabled={!id || busy || historyLoading} onClick={() => analyze(false)}>
              {busy ? 'Выполняется анализ…' : mode === 'cases' ? 'Анализировать дело' : 'Провести ИИ-анализ'}
            </button>
            {history.length > 0 && <button className="outline" disabled={busy || historyLoading}
              onClick={() => analyze(true)}>Повторить анализ</button>}
          </div>
          {error && <p role="alert" className="document-error">{error}</p>}
          <h3>История анализов</h3>
          {historyLoading ? <p role="status">Загрузка истории…</p> :
            history.length === 0 ? <p>Сохранённых анализов пока нет.</p> :
              <ol className="analysis-history">{history.map(entry => <li key={entry.id}>
                <button className="outline" aria-pressed={selected === entry.id} disabled={busy}
                  onClick={() => setSelected(entry.id)}>
                  {new Date(entry.createdAt).toLocaleString('ru-RU')}
                  {entry.id === history[0].id ? ' · Последний' : ''}
                </button>
              </li>)}</ol>}
        </div></section>
      <section className="panel" aria-busy={busy}><div className="panel-head"><b>Результаты проверки</b></div>
        <div className="analysis-content">
          {busy && <div role="status" className="analysis-progress">
            <p>{progress ? 'Анализ судебного дела' : 'Ожидание очереди или обработка моделью…'} {elapsed} сек.</p>
            {progress && <>
              <progress max={progress.total} value={progress.processed} aria-label="Прогресс анализа дела" />
              <p>Проверено {progress.processed} из {progress.total}. Успешно: {progress.successful}.</p>
              {progress.currentDocument && <p>Текущий документ: {progress.currentDocument}</p>}
            </>}
          </div>}
          {!busy && !result && <p>Выберите документ или дело и запустите анализ.</p>}
          {result && ('documents' in result ? <>
            <h2>Документы дела</h2>
            <p>Обработано {result.documents.filter(item => item.result).length} из {result.documents.length} документов.</p>
            {result.documents.some(item => item.error) && <p className="analysis-warning">Анализ дела неполный.</p>}
            {result.documents.map(item => <details className="analysis-document" key={item.documentId} open>
              <summary>{item.fileName}</summary>
              {item.result ? <AnalysisResult result={item.result} /> : <p className="document-error">{item.error}</p>}
            </details>)}
          </> : <AnalysisResult result={result} />)}
        </div></section>
    </div>
  </>
}
