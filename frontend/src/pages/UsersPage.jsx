import { useEffect, useState } from 'react'
import { api, fmtDate, ROLES } from '../api'
import { useAuth } from '../AuthContext'
import { Alert, Badge, Spinner } from '../components/Common'

export default function UsersPage() {
  const { user: me } = useAuth()
  const [rows, setRows] = useState(null)
  const [error, setError] = useState('')
  const [info, setInfo] = useState('')
  const [form, setForm] = useState({ fullName: '', email: '', password: '', role: ROLES.organiser })

  const load = () => api('/Auth/users').then(setRows).catch((e) => setError(e.message))
  useEffect(() => { load() }, [])

  async function run(fn, ok) {
    setError(''); setInfo('')
    try { await fn(); setInfo(ok); load() } catch (e) { setError(e.message) }
  }
  const changeRole = (u, role) => run(() => api(`/Auth/users/${u.id}/role`, { method: 'PUT', body: { role } }), `${u.fullName} is now ${role}`)
  const toggle = (u) => run(() => api(`/Auth/users/${u.id}/status`, { method: 'PUT', body: { isActive: !u.isActive } }), `${u.fullName} ${u.isActive ? 'deactivated' : 'activated'}`)
  const create = (e) => { e.preventDefault(); run(async () => { await api('/Auth/users', { method: 'POST', body: form }); setForm({ ...form, fullName: '', email: '', password: '' }) }, 'User created') }

  return (
    <>
      <h1>User management</h1>
      <Alert>{error}</Alert><Alert kind="success">{info}</Alert>

      <form className="card form" onSubmit={create}>
        <h3>Create user</h3>
        <div className="grid four">
          <input placeholder="Full name" required value={form.fullName} onChange={(e) => setForm({ ...form, fullName: e.target.value })} />
          <input placeholder="Email" type="email" required value={form.email} onChange={(e) => setForm({ ...form, email: e.target.value })} />
          <input placeholder="Password (min 8)" type="password" minLength={8} required value={form.password} onChange={(e) => setForm({ ...form, password: e.target.value })} />
          <select value={form.role} onChange={(e) => setForm({ ...form, role: e.target.value })}>
            {Object.values(ROLES).map((r) => <option key={r}>{r}</option>)}
          </select>
        </div>
        <div><button className="btn">Create</button></div>
      </form>

      {!rows ? <Spinner /> : (
        <div className="card scroll" style={{ marginTop: 20 }}>
          <table>
            <thead><tr><th>Name</th><th>Email</th><th>Role</th><th>Joined</th><th>Status</th><th /></tr></thead>
            <tbody>
              {rows.map((u) => (
                <tr key={u.id}>
                  <td>{u.fullName}{u.id === me.userId && <span className="muted small"> (you)</span>}</td>
                  <td>{u.email}</td>
                  <td>
                    <select value={u.role} disabled={u.id === me.userId} onChange={(e) => changeRole(u, e.target.value)}>
                      {Object.values(ROLES).map((r) => <option key={r}>{r}</option>)}
                    </select>
                  </td>
                  <td>{fmtDate(u.createdAt)}</td>
                  <td><Badge>{u.isActive ? 'Confirmed' : 'Cancelled'}</Badge> <span className="small">{u.isActive ? 'Active' : 'Disabled'}</span></td>
                  <td>{u.id !== me.userId && <button className="btn small ghost" onClick={() => toggle(u)}>{u.isActive ? 'Deactivate' : 'Activate'}</button>}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </>
  )
}
