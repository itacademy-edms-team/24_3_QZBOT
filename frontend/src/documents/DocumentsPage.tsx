import { useEffect, useRef, useState } from 'react'
import { deleteDocument, downloadDocument, listDocuments, uploadArchive, uploadDocument, type DocumentItem } from './api'
import './documents.css'

export default function DocumentsPage() {
  const [items, setItems] = useState<DocumentItem[]>([])
  const [loading, setLoading] = useState(true)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [report, setReport] = useState('')
  const [selected, setSelected] = useState<DocumentItem | null>(null)
  const [pendingFiles, setPendingFiles] = useState<File[]>([])
  const [dragging, setDragging] = useState(false)
  const dragDepth = useRef(0)
  const [note, setNote] = useState('')
  const input = useRef<HTMLInputElement>(null)

  useEffect(() => {
    let active = true
    listDocuments()
      .then(result => { if (active) setItems(result) })
      .catch(cause => { if (active) setError(cause instanceof Error ? cause.message : 'Ошибка загрузки списка.') })
      .finally(() => { if (active) setLoading(false) })
    return () => { active = false }
  }, [])

  function selectFiles(files: File[]) {
    if (busy || files.length === 0) return
    setError('')
    setReport('')
    setPendingFiles(files)
  }

  async function upload() {
    if (pendingFiles.length === 0 || busy) return
    setBusy(true); setError(''); setReport('')
    const failures: File[] = []
    const messages: string[] = []
    let uploaded = 0
    let rejected = 0
    try {
      for (const file of pendingFiles) {
        try {
          if (file.name.toLowerCase().endsWith('.zip')) {
            const result = await uploadArchive(file, note)
            uploaded += result.uploaded.length
            rejected += result.rejected.length
            messages.push(...result.rejected.map(item => item.fileName + ': ' + item.reason))
          } else {
            await uploadDocument(file, note)
            uploaded++
          }
        } catch (cause) {
          failures.push(file)
          rejected++
          messages.push(file.name + ': ' + (cause instanceof Error ? cause.message : 'Ошибка загрузки файла.'))
        }
      }
      setReport('Загружено: ' + uploaded + '. Отклонено: ' + rejected + '.')
      if (messages.length) setError(messages.join('\n'))
      setPendingFiles(failures)
      if (!failures.length) setNote('')
      if (input.current) input.current.value = ''
      setItems(await listDocuments())
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : 'Ошибка обновления списка.')
    } finally { setBusy(false) }
  }

  async function remove(item: DocumentItem) {
    if (!window.confirm(`Удалить «${item.originalFileName}»?`)) return
    setBusy(true); setError('')
    try { await deleteDocument(item.id); setItems(items.filter(current => current.id !== item.id)); setSelected(null) }
    catch (cause) { setError(cause instanceof Error ? cause.message : 'Ошибка удаления.') }
    finally { setBusy(false) }
  }

  async function download(item: DocumentItem) {
    setError('')
    try { await downloadDocument(item) }
    catch (cause) { setError(cause instanceof Error ? cause.message : 'Ошибка скачивания.') }
  }

  return <>
    <div className="heading"><div><div className="eyebrow">ФАЙЛЫ И МАТЕРИАЛЫ</div><h1>Файлы</h1><p>Документы, сканы, голосовые записи и ZIP с документами.</p></div></div>
    <input ref={input} className="visually-hidden" type="file" multiple accept=".pdf,.docx,.jpg,.jpeg,.png,.mp3,.wav,.m4a,.zip" onChange={event => selectFiles(Array.from(event.target.files ?? []))} />
    <button type="button" className={'document-drop-zone' + (dragging ? ' dragging' : '')}
      disabled={busy} onClick={() => input.current?.click()}
      onDragEnter={event => {
        event.preventDefault()
        if (!event.dataTransfer.types.includes('Files') || busy) return
        dragDepth.current++
        setDragging(true)
      }}
      onDragOver={event => {
        event.preventDefault()
        event.dataTransfer.dropEffect = busy ? 'none' : 'copy'
      }}
      onDragLeave={event => {
        event.preventDefault()
        dragDepth.current = Math.max(0, dragDepth.current - 1)
        if (!dragDepth.current) setDragging(false)
      }}
      onDrop={event => {
        event.preventDefault()
        dragDepth.current = 0
        setDragging(false)
        selectFiles(Array.from(event.dataTransfer.files))
      }}>
      <span className="document-drop-icon" aria-hidden="true">↑</span>
      <strong>{dragging ? 'Отпустите файлы для выбора' : 'Перетащите файлы сюда'}</strong>
      <span>или нажмите, чтобы выбрать один или несколько файлов</span>
      <small>PDF, DOCX, JPEG, PNG, MP3, WAV, M4A, ZIP</small>
    </button>
    {pendingFiles.length > 0 && (
      <form className="panel document-upload-note" onSubmit={event => {
        event.preventDefault()
        if (!busy) void upload()
      }}>
        <div><strong>Выбрано файлов: {pendingFiles.length}</strong>
          <ul className="document-pending-files">{pendingFiles.map((file, index) =>
            <li key={index}><span>{file.name} ({Math.ceil(file.size / 1024)} КБ)</span>
              <button type="button" className="outline" disabled={busy} aria-label={'Убрать ' + file.name}
                onClick={() => setPendingFiles(current => current.filter((_, position) => position !== index))}>Убрать</button>
            </li>)}</ul>
        </div>
        <label htmlFor="document-note">Уточнение для ИИ (необязательно)</label>
        <textarea id="document-note" value={note} maxLength={4000} rows={3} disabled={busy}
          onChange={event => setNote(event.target.value)} />
        <button className="primary" disabled={busy}>{busy ? "Загрузка…" : "Загрузить"}</button>
      </form>
    )}
    {error && <div className="document-error" role="alert">{error}</div>}
    {report && <div className="document-report" role="status">{report}</div>}
    {loading ? <p>Загружаем список…</p> : items.length === 0 ? <div className="panel document-empty">Пока нет файлов. Загрузите PDF/DOCX/JPEG/PNG до 10 МБ или MP3/WAV/M4A до 25 МБ.</div> : <section className="panel document-list"><div className="document-list-head"><span>НАЗВАНИЕ</span><span>РАЗМЕР</span><span>ЗАГРУЖЕН</span><span>ДЕЙСТВИЯ</span></div>{items.map(item => <div className="document-list-row" key={item.id}><button className="document-link" onClick={() => setSelected(item)}>{item.originalFileName}</button><span>{(item.sizeBytes / 1024).toFixed(1)} КБ</span><span>{new Date(item.uploadedAt).toLocaleDateString('ru-RU')}</span><div><button onClick={() => void download(item)}>Скачать</button><button disabled={busy} onClick={() => void remove(item)}>Удалить</button></div></div>)}</section>}
    {selected && <div className="panel document-details"><div><h2>{selected.originalFileName}</h2><button onClick={() => setSelected(null)} aria-label="Закрыть">×</button></div><p>Тип: {selected.contentType}</p><p>Размер: {selected.sizeBytes} байт</p><p>Загружен: {new Date(selected.uploadedAt).toLocaleString('ru-RU')}</p><p>SHA-256: <code>{selected.sha256}</code></p>{selected.note && <p className="document-note">{selected.archiveUploadId ? 'Уточнение к ZIP: ' : 'Уточнение к файлу: '}{selected.note}</p>}</div>}
  </>
}
