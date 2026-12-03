import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { api, fmtDateTime, fmtMoney } from '../api'
import { Alert, Badge, Spinner } from '../components/Common'

export default function MyBookingsPage() {
  const [rows, setRows] = useState(null)
  const [error, setError] = useState('')

  const load = () => api('/Booking/mine').then(setRows).catch((e) => setError(e.message))
  useEffect(() => { load() }, [])

  async function cancel(id) {
    if (!confirm('Cancel this booking?')) return
    try { await api(`/Booking/${id}/cancel`, { method: 'PUT' }); load() } catch (e) { setError(e.message) }
  }

  return (
    <>
      <h1>My bookings</h1>
      <Alert>{error}</Alert>
      {!rows ? <Spinner /> : rows.length === 0 ? (
        <p className="muted">You have no bookings yet. <Link to="/">Browse events</Link></p>
      ) : (
        <div className="card scroll">
          <table>
            <thead><tr><th>Event</th><th>Date</th><th>Tickets</th><th>Total</th><th>Status</th><th>Booked on</th><th /></tr></thead>
            <tbody>
              {rows.map((b) => (
                <tr key={b.id}>
                  <td><Link to={`/events/${b.eventId}`}>{b.eventTitle}</Link><div className="muted small">{b.eventLocation}</div></td>
                  <td>{fmtDateTime(b.eventStart)}</td>
                  <td>{b.numberOfTickets}</td>
                  <td>{fmtMoney(b.totalPrice)}</td>
                  <td><Badge>{b.status}</Badge>{b.attended && <div className="small">✅ attended</div>}</td>
                  <td>{fmtDateTime(b.bookingDate)}</td>
                  <td>{b.status !== 'Cancelled' && !b.attended && <button className="btn small danger" onClick={() => cancel(b.id)}>Cancel</button>}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </>
  )
}
