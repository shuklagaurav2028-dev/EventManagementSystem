import { useEffect, useState } from 'react'
import { api, fmtDate, fmtMoney } from '../api'
import { useAuth } from '../AuthContext'
import { Alert, Badge, SeatBar, Spinner, Stat } from '../components/Common'

export default function DashboardPage() {
  const { isAdmin } = useAuth()
  const [s, setS] = useState(null)
  const [events, setEvents] = useState([])
  const [cats, setCats] = useState([])
  const [error, setError] = useState('')

  useEffect(() => {
    Promise.all([api('/Reports/summary'), api('/Reports/events'), api('/Reports/categories')])
      .then(([a, b, c]) => { setS(a); setEvents(b); setCats(c) })
      .catch((e) => setError(e.message))
  }, [])

  if (!s) return error ? <Alert>{error}</Alert> : <Spinner />
  const maxSeats = Math.max(1, ...cats.map((c) => c.confirmedSeats))

  return (
    <>
      <h1>{isAdmin ? 'Platform dashboard' : 'My dashboard'}</h1>
      <div className="grid stats">
        <Stat label="Events" value={s.totalEvents} hint={`${s.publishedEvents} published · ${s.draftEvents} draft`} />
        <Stat label="Confirmed seats" value={s.confirmedSeats} hint={`of ${s.totalSeats} offered`} />
        <Stat label="Average fill rate" value={`${s.averageFillRate}%`} />
        <Stat label="Revenue" value={fmtMoney(s.revenue)} hint="confirmed bookings" />
        <Stat label="Waitlisted" value={s.waitlistedBookings} />
        <Stat label="Cancelled bookings" value={s.cancelledBookings} />
        {isAdmin && <Stat label="Users" value={s.totalUsers} hint={`${s.totalOrganisers} organisers · ${s.totalParticipants} participants`} />}
      </div>

      <div className="grid two" style={{ marginTop: 20 }}>
        <div className="card">
          <h3>Seats booked by category</h3>
          {cats.length === 0 && <p className="muted">No data yet.</p>}
          {cats.map((c) => (
            <div key={c.category} className="barrow">
              <span>{c.category}</span>
              <div className="bar"><div style={{ width: `${(c.confirmedSeats / maxSeats) * 100}%` }} /></div>
              <b>{c.confirmedSeats}</b>
            </div>
          ))}
        </div>
        <div className="card">
          <h3>Event status</h3>
          {[['Published', s.publishedEvents], ['Draft', s.draftEvents], ['Completed', s.completedEvents], ['Cancelled', s.cancelledEvents]].map(([k, v]) => (
            <div key={k} className="row between pad-s"><Badge>{k}</Badge><b>{v}</b></div>
          ))}
        </div>
      </div>

      <div className="card scroll" style={{ marginTop: 20 }}>
        <h3>Event performance</h3>
        <table>
          <thead><tr><th>Event</th><th>Date</th><th>Status</th><th>Fill</th><th>Confirmed</th><th>Waitlist</th><th>Cancelled</th><th>Attended</th><th>Revenue</th></tr></thead>
          <tbody>
            {events.map((e) => (
              <tr key={e.eventId}>
                <td>{e.title}<div className="muted small">{e.category}</div></td>
                <td>{fmtDate(e.startDate)}</td>
                <td><Badge>{e.status}</Badge></td>
                <td style={{ minWidth: 110 }}>{e.fillRate}%<SeatBar booked={e.confirmedSeats} capacity={e.capacity} /></td>
                <td>{e.confirmedSeats}/{e.capacity}</td>
                <td>{e.waitlistedBookings}</td>
                <td>{e.cancelledBookings}</td>
                <td>{e.attended}</td>
                <td>{fmtMoney(e.revenue)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </>
  )
}
