import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { api, fmtDateTime, fmtMoney } from '../api'
import { useAuth } from '../AuthContext'
import { Alert, Badge, SeatBar, Spinner } from '../components/Common'

export default function ManageEventsPage() {
  const { isAdmin } = useAuth()
  const [rows, setRows] = useState(null)
  const [status, setStatus] = useState('')
  const [error, setError] = useState('')
  const [info, setInfo] = useState('')

  const load = () => {
    const q = new URLSearchParams({ mine: String(!isAdmin) })
    if (status) q.set('status', status)
    api(`/Event?${q}`).then(setRows).catch((e) => setError(e.message))
  }
  // eslint-disable-next-line react-hooks/exhaustive-deps
  useEffect(() => { load() }, [status])

  async function act(id, action, confirmText) {
    if (confirmText && !confirm(confirmText)) return
    setError(''); setInfo('')
    try {
      if (action === 'delete') await api(`/Event/${id}`, { method: 'DELETE' })
      else await api(`/Event/${id}/${action}`, { method: 'POST' })
      setInfo(`Done: ${action}`)
      load()
    } catch (e) { setError(e.message) }
  }

  return (
    <>
      <div className="row between wrap">
        <h1>{isAdmin ? 'All events' : 'My events'}</h1>
        <div className="row gap">
          <select value={status} onChange={(e) => setStatus(e.target.value)}>
            <option value="">All statuses</option>
            {['Draft', 'Published', 'Completed', 'Cancelled'].map((s) => <option key={s}>{s}</option>)}
          </select>
          <Link to="/organiser/events/new" className="btn">+ New event</Link>
        </div>
      </div>
      <Alert>{error}</Alert><Alert kind="success">{info}</Alert>
      {!rows ? <Spinner /> : rows.length === 0 ? <p className="muted">No events yet.</p> : (
        <div className="card scroll">
          <table>
            <thead><tr><th>Event</th><th>Starts</th><th>Seats</th><th>Price</th><th>Status</th><th>Actions</th></tr></thead>
            <tbody>
              {rows.map((e) => (
                <tr key={e.id}>
                  <td><Link to={`/events/${e.id}`}>{e.title}</Link><div className="muted small">{e.category} · {e.organiserName}</div></td>
                  <td>{fmtDateTime(e.startDate)}</td>
                  <td style={{ minWidth: 130 }}>{e.bookedSeats}/{e.capacity}{e.waitlistCount > 0 && <span className="muted small"> (+{e.waitlistCount} waiting)</span>}<SeatBar booked={e.bookedSeats} capacity={e.capacity} /></td>
                  <td>{fmtMoney(e.price)}</td>
                  <td><Badge>{e.status}</Badge></td>
                  <td className="actions">
                    {(e.status === 'Draft' || e.status === 'Published') && <Link className="btn small ghost" to={`/organiser/events/${e.id}/edit`}>Edit</Link>}
                    {e.status === 'Draft' && <button className="btn small" onClick={() => act(e.id, 'publish')}>Publish</button>}
                    {e.status !== 'Draft' && <Link className="btn small ghost" to={`/organiser/events/${e.id}/participants`}>Participants</Link>}
                    {e.status === 'Published' && <button className="btn small ghost" onClick={() => act(e.id, 'complete', 'Mark this event as completed?')}>Complete</button>}
                    {(e.status === 'Draft' || e.status === 'Published') && <button className="btn small danger" onClick={() => act(e.id, 'cancel', 'Cancel this event? All bookings will be cancelled and participants notified.')}>Cancel</button>}
                    {e.status === 'Draft' && <button className="btn small danger ghost" onClick={() => act(e.id, 'delete', 'Delete this draft permanently?')}>Delete</button>}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </>
  )
}
