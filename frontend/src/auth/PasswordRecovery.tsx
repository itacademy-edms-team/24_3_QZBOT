import { useState, type FormEvent } from 'react'
import { forgotPassword, resetPassword } from './api'

function PasswordRecovery({ reset }: { reset: boolean }) {
  const [link] = useState(() => {
    const parameters = new URLSearchParams(window.location.search)
    return { email: parameters.get('email') ?? '', token: parameters.get('token') ?? '' }
  })
  const [email, setEmail] = useState(link.email)
  const [password, setPassword] = useState('')
  const [confirmation, setConfirmation] = useState('')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [complete, setComplete] = useState(false)
  const validLink = !reset || Boolean(link.email && link.token)

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (reset && password !== confirmation) {
      setError('Пароли не совпадают.')
      return
    }

    setBusy(true)
    setError('')
    try {
      if (reset) {
        await resetPassword(link.email, link.token, password)
        window.history.replaceState(null, '', '/reset-password')
        setPassword('')
        setConfirmation('')
      } else {
        await forgotPassword(email)
      }
      setComplete(true)
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : 'Не удалось выполнить запрос.')
    } finally {
      setBusy(false)
    }
  }

  return <main className="auth-page">
    <div className="auth-decoration" aria-hidden="true">§</div>
    <section className="auth-card">
      <div className="auth-brand"><span>§</span><div><b>Второе мнение</b><small>Алгоритм правосудия</small></div></div>
      <div className="auth-eyebrow">РАБОЧЕЕ ПРОСТРАНСТВО</div>
      <h1>{complete ? (reset ? 'Пароль изменён' : 'Проверьте почту') : (reset ? 'Новый пароль' : 'Восстановление пароля')}</h1>
      {complete ? <>
        <div className="auth-success" role="status">{reset
          ? 'Пароль успешно изменён. Теперь можно войти с новым паролем.'
          : 'Если аккаунт существует, на указанную почту отправлено письмо со ссылкой для смены пароля. Проверьте также папку «Спам».'}</div>
        {!reset && <button className="auth-switch" type="button" onClick={() => setComplete(false)}>Отправить повторно</button>}
      </> : !validLink ? <>
        <div className="auth-error" role="alert">Ссылка неполная или недействительная.</div>
        <a className="auth-switch" href="/forgot-password">Запросить новое письмо</a>
      </> : <>
        <p className="auth-subtitle">{reset ? 'Придумайте новый пароль для своего аккаунта.' : 'Укажите электронную почту, которую использовали при регистрации.'}</p>
        <form onSubmit={event => void submit(event)}>
          <label htmlFor="recovery-email">Электронная почта</label>
          <input id="recovery-email" type="email" autoComplete="username" required value={email} onChange={event => setEmail(event.target.value)} placeholder="name@example.com" disabled={busy || reset} />
          {reset && <>
            <label htmlFor="new-password">Новый пароль</label>
            <input id="new-password" type="password" autoComplete="new-password" required minLength={8} value={password} onChange={event => setPassword(event.target.value)} placeholder="Введите новый пароль" disabled={busy} />
            <p className="auth-hint">Не менее 8 символов: заглавная и строчная буквы, цифра.</p>
            <label htmlFor="confirm-new-password">Повторите пароль</label>
            <input id="confirm-new-password" type="password" autoComplete="new-password" required value={confirmation} onChange={event => setConfirmation(event.target.value)} placeholder="Повторите пароль" disabled={busy} />
          </>}
          {error && <div className="auth-error" role="alert">{error}</div>}
          <button className="auth-submit" type="submit" disabled={busy}>{busy ? 'Подождите…' : reset ? 'Сохранить пароль' : 'Отправить письмо'}</button>
        </form>
        {reset && <p className="auth-note"><a className="auth-switch" href="/forgot-password">Запросить новую ссылку</a></p>}
      </>}
      <p className="auth-note"><a className="auth-switch" href="/">Вернуться ко входу</a></p>
    </section>
    <p className="auth-disclaimer">Система не принимает судебные решения и не заменяет судью.</p>
  </main>
}

export default PasswordRecovery
