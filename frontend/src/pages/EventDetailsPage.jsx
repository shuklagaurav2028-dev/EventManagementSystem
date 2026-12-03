import { useEffect, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { api, fmtDateTime, fmtMoney, toDate } from '../api'
import { useAuth } from '../AuthContext'
import { Alert, Badge, SeatBar, Spinner } from '../components/Common'

export default function EventDetailsPage() {
  const { id } = useParams()
  const { user } = useAuth()
  const navigate = useNavigate()
  const [ev, setEv] = useState(null)
  const [mine, setMine] = useState(null) // my active booking for this event
  const [tickets, setTickets] = useState(1)
  const [error, setError] = useState('')
  const [info, setInfo] = useState('')
  const [busy, setBusy] = useState(false)

  const load = () =>
    Promise.all([
      api(`/Event/${id}`),
      user ? api('/Booking/mine') : Promise.resolve([]),
    ]).then(([e, all]) => {
      setEv(e)
      setMine(all.find((b) => b.eventId === Number(id) && b.status !== 'Cancelled') || null)
    }).catch((e) => setError(e.message))
  // eslint-disable-next-line react-hooks/exhaustive-deps
  useEffect(() => { load() }, [id, user?.userId])

  async function book() {
    if (!user) return navigate('/login', { state: { from: `/events/${id}` } })
    setBusy(true); setError(''); setInfo('')
    try {
      const b = await api('/Booking', { method: 'POST', body: { eventId: Number(id), numberOfTickets: Number(tickets) } })
      setInfo(b.status === 'Confirmed' ? 'Booking confirmed! 🎉' : 'Event is full – you were added to the waitlist.')
      await load()
    } catch (e) { setError(e.message) } finally { setBusy(false) }
  }

  async function cancel() {
    if (!confirm('Cancel your booking?')) return
    setBusy(true); setError(''); setInfo('')
    try {
      await api(`/Booking/${mine.id}/cancel`, { method: 'PUT' })
      setInfo('Booking cancelled.')
      await load()
    } catch (e) { setError(e.message) } finally { setBusy(false) }
  }

  if (!ev) return error ? <Alert>{error}</Alert> : <Spinner />

  const started = toDate(ev.startDate) <= new Date()
  const closed = ev.status !== 'Published' || started

  return (
    <div className="card">
      <Link to="/" className="small">← All events</Link>
      <div className="row between wrap">
        <h1>{ev.title}</h1>
        <Badge>{ev.status}</Badge>
      </div>
      <p><span className="tag">{ev.category}</span></p>
      <p>{ev.description}</p>
      <div className="grid two small">
        <div>📅 <b>Starts:</b> {fmtDateTime(ev.startDate)}</div>
        <div>🏁 <b>Ends:</b> {fmtDateTime(ev.endDate)}</div>
        <div>📍 <b>Venue:</b> {ev.location}</div>
        <div>💳 <b>Price:</b> {fmtMoney(ev.price)} per ticket</div>
        <div>👤 <b>Organiser:</b> {ev.organiserName || '—'}</div>
        <div>🪑 <b>Seats:</b> {ev.bookedSeats}/{ev.capacity} booked{ev.waitlistCount > 0 && ` · ${ev.waitlistCount} waiting`}</div>
      </div>
      <SeatBar booked={ev.bookedSeats} capacity={ev.capacity} />

      <hr />
      <Alert>{error}</Alert>
      <Alert kind="success">{info}</Alert>

      {mine ? (
        <div className="row between wrap">
          <div>
            Your booking: <Badge>{mine.status}</Badge> · {mine.numberOfTickets} ticket(s) · total {fmtMoney(mine.totalPrice)}
            {mine.status === 'Waitlisted' && <div className="muted small">You will be confirmed automatically if a seat becomes free.</div>}
          </div>
          {!mine.attended && <button className="btn danger" disabled={busy} onClick={cancel}>Cancel booking</button>}
        </div>
      ) : closed ? (
        <p className="muted">Registration is closed for this event.</p>
      ) : (
        <div className="row gap wrap">
          <label className="inline">Tickets
            <select value={tickets} onChange={(e) => setTickets(e.target.value)}>
              {[1, 2, 3, 4, 5].map((n) => <option key={n}>{n}</option>)}
            </select>
          </label>
          <button className="btn" disabled={busy} onClick={book}>
            {ev.availableSeats >= tickets ? `Book now · ${fmtMoney(ev.price * tickets)}` : 'Join waitlist'}
          </button>
          {!user && <span className="muted small">You need to log in first.</span>}
        </div>
      )}
    </div>
  )
}
