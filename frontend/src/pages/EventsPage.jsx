import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { api, fmtDateTime, fmtMoney } from '../api'
import { Alert, Badge, SeatBar, Spinner } from '../components/Common'

export default function EventsPage() {
  const [events, setEvents] = useState(null)
  const [categories, setCategories] = useState([])
  const [search, setSearch] = useState('')
  const [category, setCategory] = useState('')
  const [error, setError] = useState('')

  useEffect(() => { api('/Event/categories').then(setCategories).catch(() => {}) }, [])

  useEffect(() => {
    const t = setTimeout(() => {
      const q = new URLSearchParams()
      if (search) q.set('search', search)
      if (category) q.set('category', category)
      api(`/Event?${q}`).then(setEvents).catch((e) => setError(e.message))
    }, 250) // debounce typing
    return () => clearTimeout(t)
  }, [search, category])

  return (
    <>
      <div className="row between wrap">
        <h1>Upcoming events</h1>
        <div className="row gap">
          <input placeholder="Search title, venue…" value={search} onChange={(e) => setSearch(e.target.value)} />
          <select value={category} onChange={(e) => setCategory(e.target.value)}>
            <option value="">All categories</option>
            {categories.map((c) => <option key={c}>{c}</option>)}
          </select>
        </div>
      </div>
      <Alert>{error}</Alert>
      {!events ? <Spinner /> : events.length === 0 ? (
        <p className="muted center pad">No events found.</p>
      ) : (
        <div className="grid">
          {events.map((e) => (
            <Link key={e.id} to={`/events/${e.id}`} className="card event-card">
              <div className="row between">
                <span className="tag">{e.category}</span>
                {e.status !== 'Published' && <Badge>{e.status}</Badge>}
              </div>
              <h3>{e.title}</h3>
              <p className="muted small">📅 {fmtDateTime(e.startDate)}<br />📍 {e.location}</p>
              <SeatBar booked={e.bookedSeats} capacity={e.capacity} />
              <div className="row between small">
                <span>{e.availableSeats > 0 ? `${e.availableSeats} seats left` : <b className="red-text">Full · waitlist open</b>}</span>
                <b>{fmtMoney(e.price)}</b>
              </div>
            </Link>
          ))}
        </div>
      )}
    </>
  )
}
