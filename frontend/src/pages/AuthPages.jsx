import { useState } from 'react'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import { api } from '../api'
import { useAuth } from '../AuthContext'
import { Alert } from '../components/Common'

export function LoginPage() {
  const { login } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const [form, setForm] = useState({ email: '', password: '' })
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)

  async function submit(e) {
    e.preventDefault()
    setBusy(true); setError('')
    try {
      await login(form.email, form.password)
      navigate(location.state?.from || '/', { replace: true })
    } catch (err) { setError(err.message) } finally { setBusy(false) }
  }

  return (
    <form className="card narrow form" onSubmit={submit}>
      <h1>Login</h1>
      <Alert>{error}</Alert>
      <label>Email
        <input type="email" required autoComplete="username" value={form.email}
          onChange={(e) => setForm({ ...form, email: e.target.value })} />
      </label>
      <label>Password
        <input type="password" required autoComplete="current-password" value={form.password}
          onChange={(e) => setForm({ ...form, password: e.target.value })} />
      </label>
      <button className="btn" disabled={busy}>{busy ? 'Signing in…' : 'Login'}</button>
      <p className="muted small"><Link to="/forgot-password">Forgot password?</Link> · New here? <Link to="/register">Create an account</Link></p>
    </form>
  )
}

export function RegisterPage() {
  const navigate = useNavigate()
  const [form, setForm] = useState({ fullName: '', email: '', password: '' })
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)

  async function submit(e) {
    e.preventDefault()
    setBusy(true); setError('')
    try {
      await api('/Auth/register', { method: 'POST', body: form })
      navigate('/login', { replace: true })
    } catch (err) { setError(err.message) } finally { setBusy(false) }
  }

  return (
    <form className="card narrow form" onSubmit={submit}>
      <h1>Create account</h1>
      <p className="muted small">New accounts are Participants. A Super Admin can promote you to Event Organiser.</p>
      <Alert>{error}</Alert>
      <label>Full name
        <input required minLength={2} value={form.fullName} onChange={(e) => setForm({ ...form, fullName: e.target.value })} />
      </label>
      <label>Email
        <input type="email" required value={form.email} onChange={(e) => setForm({ ...form, email: e.target.value })} />
      </label>
      <label>Password (min 8 characters)
        <input type="password" required minLength={8} autoComplete="new-password" value={form.password}
          onChange={(e) => setForm({ ...form, password: e.target.value })} />
      </label>
      <button className="btn" disabled={busy}>{busy ? 'Creating…' : 'Register'}</button>
      <p className="muted small">Already registered? <Link to="/login">Login</Link></p>
    </form>
  )
}

export function ForgotPasswordPage() {
  const [step, setStep] = useState(1)
  const [email, setEmail] = useState('')
  const [token, setToken] = useState('')
  const [newPassword, setNewPassword] = useState('')
  const [info, setInfo] = useState('')
  const [error, setError] = useState('')

  async function requestToken(e) {
    e.preventDefault(); setError(''); setInfo('')
    try {
      const d = await api('/Auth/forgot-password', { method: 'POST', body: { email } })
      setInfo(d.message)
      // demo / development mode returns the token so it can be tested without an e-mail server
      if (d.resetToken) setToken(d.resetToken)
      setStep(2)
    } catch (err) { setError(err.message) }
  }

  async function reset(e) {
    e.preventDefault(); setError(''); setInfo('')
    try {
      const d = await api('/Auth/reset-password', { method: 'POST', body: { email, token, newPassword } })
      setInfo(d.message); setStep(3)
    } catch (err) { setError(err.message) }
  }

  return (
    <div className="card narrow form">
      <h1>Reset password</h1>
      <Alert>{error}</Alert>
      <Alert kind="success">{info}</Alert>
      {step === 1 && (
        <form className="form" onSubmit={requestToken}>
          <label>Email<input type="email" required value={email} onChange={(e) => setEmail(e.target.value)} /></label>
          <button className="btn">Send reset token</button>
        </form>
      )}
      {step === 2 && (
        <form className="form" onSubmit={reset}>
          <label>Reset token<input required value={token} onChange={(e) => setToken(e.target.value)} /></label>
          <label>New password<input type="password" required minLength={8} value={newPassword} onChange={(e) => setNewPassword(e.target.value)} /></label>
          <button className="btn">Set new password</button>
        </form>
      )}
      {step === 3 && <Link className="btn" to="/login">Go to login</Link>}
    </div>
  )
}
