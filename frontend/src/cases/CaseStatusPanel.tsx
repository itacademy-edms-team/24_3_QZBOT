import { useEffect, useState } from 'react'
import { createCaseStatus, listCaseStatuses, setCaseStatus, type CourtCase, type CourtCaseStatus } from './api'

const maxStatusNameLength = 50

export default function CaseStatusPanel({ item, onStatusChange }: {
  item: CourtCase; onStatusChange: (caseId: string, status: CourtCaseStatus) => void
}) {
  const [statuses, setStatuses] = useState<CourtCaseStatus[]>([])
  const [name, setName] = useState('')
  const [loading, setLoading] = useState(true)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')

  useEffect(() => {
    let active = true
    listCaseStatuses()
      .then(items => { if (active) setStatuses(items) })
      .catch(cause => {
        if (active) setError(cause instanceof Error ? cause.message : 'Не удалось загрузить статусы.')
      })
      .finally(() => { if (active) setLoading(false) })
    return () => { active = false }
  }, [])

  async function assign(statusId: number) {
    const status = statuses.find(option => option.id === statusId)
    if (!status || status.id === item.status.id || busy) return

    setBusy(true)
    setError('')
    setNotice('')
    try {
      await setCaseStatus(item.id, status.id)
      onStatusChange(item.id, status)
      setNotice('Статус обновлён.')
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : 'Не удалось назначить статус.')
    } finally {
      setBusy(false)
    }
  }

  async function create() {
    const trimmedName = name.trim()
    if (!trimmedName || loading || busy) return

    setBusy(true)
    setError('')
    setNotice('')
    try {
      const status = await createCaseStatus(trimmedName)
      setStatuses(current => [...current, status])
      setName('')
      setNotice('Статус создан. Его можно выбрать в списке.')
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : 'Не удалось создать статус.')
    } finally {
      setBusy(false)
    }
  }

  return <section className="panel case-status-panel">
    <h2>Статус дела</h2>
    <div className="case-form">
      <label htmlFor="case-status">Текущий статус</label>
      <select id="case-status" value={item.status.id} disabled={loading || busy || !statuses.length}
        onChange={event => void assign(Number(event.target.value))}>
        {!statuses.some(status => status.id === item.status.id) &&
          <option value={item.status.id}>{item.status.name}</option>}
        {statuses.map(status => <option value={status.id} key={status.id}>{status.name}</option>)}
      </select>
    </div>
    <form className="case-form" onSubmit={event => { event.preventDefault(); void create() }}>
      <label htmlFor="case-status-name">Название личного статуса</label>
      <input id="case-status-name" value={name} onChange={event => setName(event.target.value)}
        maxLength={maxStatusNameLength} disabled={loading || busy} required />
      <button className="outline" disabled={loading || busy || !name.trim()}>Создать статус</button>
    </form>
    {loading && <p role="status">Загружаем статусы…</p>}
    {error && <p role="alert" className="document-error">{error}</p>}
    {notice && <p role="status">{notice}</p>}
  </section>
}
