import { useEffect, useState } from 'react'
import { api } from '../api'
import { useAuth } from '../AuthContext'
import { Alert, Spinner } from '../components/Common'

export default function ProfilePage() {
  const { updateName } = useAuth()
  const [p, setP] = useState(null)
  const [form, setForm] = useState({ fullName: '', currentPassword: '', newPassword: '' })
  const [msg, setMsg] = useState('')
  const [error, setError] = useState('')

  useEffect(() => {
    api('/Auth/profile').then((d) => { setP(d); setForm((f) => ({ ...f, fullName: d.fullName })) }).catch((e) => setError(e.message))
  }, [])

  async function save(e) {
    e.preventDefault(); setMsg(''); setError('')
    try {
      const body = { fullName: form.fullName }
      if (form.newPassword) { body.currentPassword = form.currentPassword; body.newPassword = form.newPassword }
      const d = await api('/Auth/profile', { method: 'PUT', body })
      setP(d); updateName(d.fullName)
      setForm((f) => ({ ...f, currentPassword: '', newPassword: '' }))
      setMsg('Profile updated.')
    } catch (err) { setError(err.message) }
  }

  if (!p) return error ? <Alert>{error}</Alert> : <Spinner />
  return (
    <form className="card narrow form" onSubmit={save}>
      <h1>My profile</h1>
      <Alert>{error}</Alert><Alert kind="success">{msg}</Alert>
      <p className="muted">{p.email} · {p.role}</p>
      <label>Full name<input required minLength={2} value={form.fullName} onChange={(e) => setForm({ ...form, fullName: e.target.value })} /></label>
      <h3>Change password <span className="muted small">(optional)</span></h3>
      <label>Current password<input type="password" autoComplete="current-password" value={form.currentPassword} onChange={(e) => setForm({ ...form, currentPassword: e.target.value })} /></label>
      <label>New password<input type="password" minLength={8} autoComplete="new-password" value={form.newPassword} onChange={(e) => setForm({ ...form, newPassword: e.target.value })} /></label>
      <button className="btn">Save changes</button>
    </form>
  )
}
