import { useEffect, useState } from 'react'
import { api, fmtDateTime } from '../api'
import { Alert, Spinner } from '../components/Common'

const ICON = { BookingConfirmation: '✅', Waitlist: '⏳', Cancellation: '❌', Reminder: '⏰', EventUpdate: '📝' }

export default function NotificationsPage() {
  const [rows, setRows] = useState(null)
  const [error, setError] = useState('')
  const load = () => api('/Notification').then(setRows).catch((e) => setError(e.message))
  useEffect(() => { load() }, [])

  async function markAll() { await api('/Notification/read-all', { method: 'PUT' }); load() }
  async function markOne(n) { if (!n.isRead) { await api(`/Notification/${n.id}/read`, { method: 'PUT' }); load() } }

  return (
    <>
      <div className="row between"><h1>Notifications</h1><button className="btn ghost" onClick={markAll}>Mark all as read</button></div>
      <Alert>{error}</Alert>
      {!rows ? <Spinner /> : rows.length === 0 ? <p className="muted">Nothing here yet.</p> : (
        <div className="card list">
          {rows.map((n) => (
            <div key={n.id} className={`note ${n.isRead ? '' : 'unread'}`} onClick={() => markOne(n)}>
              <span className="icon">{ICON[n.type] || '🔔'}</span>
              <div><b>{n.title}</b><div>{n.message}</div><div className="muted small">{fmtDateTime(n.createdAt)}</div></div>
            </div>
          ))}
        </div>
      )}
    </>
  )
}
