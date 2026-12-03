import { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { api, fmtDateTime, fmtMoney } from '../api'
import { Alert, Badge, Spinner } from '../components/Common'

export default function ParticipantsPage() {
  const { id } = useParams()
  const [ev, setEv] = useState(null)
  const [rows, setRows] = useState(null)
  const [filter, setFilter] = useState('')
  const [error, setError] = useState('')

  const load = () => Promise.all([api(`/Event/${id}`), api(`/Booking/event/${id}`)])
    .then(([e, b]) => { setEv(e); setRows(b) }).catch((e) => setError(e.message))
  // eslint-disable-next-line react-hooks/exhaustive-deps
  useEffect(() => { load() }, [id])

  async function checkIn(b) {
    try { await api(`/Booking/${b.id}/checkin`, { method: 'PUT' }); load() } catch (e) { setError(e.message) }
  }
  async function cancel(b) {
    if (!confirm(`Cancel booking of ${b.userName}?`)) return
    try { await api(`/Booking/${b.id}/cancel`, { method: 'PUT' }); load() } catch (e) { setError(e.message) }
  }
  async function exportCsv() {
    try {
      const blob = await api(`/Reports/events/${id}/attendance.csv`, { blob: true })
      const url = URL.createObjectURL(blob)
      const a = document.createElement('a')
      a.href = url; a.download = `attendance-event-${id}.csv`; a.click()
      URL.revokeObjectURL(url)
    } catch (e) { setError(e.message) }
  }

  if (!rows) return error ? <Alert>{error}</Alert> : <Spinner />
  const shown = rows.filter((b) => !filter || b.status === filter)

  return (
    <>
      <Link to="/organiser/events" className="small">← Manage events</Link>
      <div className="row between wrap">
        <h1>Participants – {ev?.title}</h1>
        <div className="row gap">
          <select value={filter} onChange={(e) => setFilter(e.target.value)}>
            <option value="">All</option><option>Confirmed</option><option>Waitlisted</option><option>Cancelled</option>
          </select>
          <button className="btn ghost" onClick={exportCsv}>⬇ Export CSV</button>
        </div>
      </div>
      <p className="muted">{ev?.bookedSeats}/{ev?.capacity} seats booked · {ev?.waitlistCount} on waitlist · {rows.filter((b) => b.attended).length} checked in</p>
      <Alert>{error}</Alert>
      <div className="card scroll">
        <table>
          <thead><tr><th>Participant</th><th>Tickets</th><th>Paid</th><th>Status</th><th>Booked on</th><th>Attendance</th><th /></tr></thead>
          <tbody>
            {shown.length === 0 && <tr><td colSpan={7} className="muted center">No bookings.</td></tr>}
            {shown.map((b) => (
              <tr key={b.id}>
                <td>{b.userName}<div className="muted small">{b.userEmail}</div></td>
                <td>{b.numberOfTickets}</td>
                <td>{b.status === 'Confirmed' ? fmtMoney(b.totalPrice) : '—'}</td>
                <td><Badge>{b.status}</Badge></td>
                <td>{fmtDateTime(b.bookingDate)}</td>
                <td>{b.attended ? `✅ ${fmtDateTime(b.checkInTime)}` : '—'}</td>
                <td className="actions">
                  {b.status === 'Confirmed' && !b.attended && <button className="btn small" onClick={() => checkIn(b)}>Check in</button>}
                  {b.status !== 'Cancelled' && !b.attended && <button className="btn small danger ghost" onClick={() => cancel(b)}>Cancel</button>}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </>
  )
}
