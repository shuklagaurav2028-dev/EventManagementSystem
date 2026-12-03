import { useEffect, useState } from 'react'
import { useNavigate, useParams } from 'react-router-dom'
import { api, fromInputValue, toInputValue } from '../api'
import { Alert, Spinner } from '../components/Common'

const CATEGORIES = ['Workshop', 'Hackathon', 'Webinar', 'Conference', 'Cultural', 'Sports', 'General']
const EMPTY = { title: '', description: '', category: 'Workshop', startDate: '', endDate: '', location: '', capacity: 50, price: 0 }

export default function EventFormPage() {
  const { id } = useParams()
  const editing = Boolean(id)
  const navigate = useNavigate()
  const [form, setForm] = useState(EMPTY)
  const [loading, setLoading] = useState(editing)
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)

  useEffect(() => {
    if (!editing) return
    api(`/Event/${id}`).then((e) => {
      setForm({ ...e, startDate: toInputValue(e.startDate), endDate: toInputValue(e.endDate) })
    }).catch((e) => setError(e.message)).finally(() => setLoading(false))
  }, [id, editing])

  const set = (k) => (e) => setForm({ ...form, [k]: e.target.value })

  async function submit(e) {
    e.preventDefault(); setError('')
    if (new Date(form.endDate) <= new Date(form.startDate)) return setError('End date must be after the start date.')
    setBusy(true)
    try {
      const body = {
        title: form.title, description: form.description, category: form.category, location: form.location,
        capacity: Number(form.capacity), price: Number(form.price),
        startDate: fromInputValue(form.startDate), endDate: fromInputValue(form.endDate),
      }
      if (editing) await api(`/Event/${id}`, { method: 'PUT', body })
      else await api('/Event', { method: 'POST', body })
      navigate('/organiser/events')
    } catch (err) { setError(err.message) } finally { setBusy(false) }
  }

  if (loading) return <Spinner />
  return (
    <form className="card form" style={{ maxWidth: 720, margin: '0 auto' }} onSubmit={submit}>
      <h1>{editing ? 'Edit event' : 'New event'}</h1>
      {!editing && <p className="muted small">New events are saved as drafts. Publish them from the event list when ready.</p>}
      <Alert>{error}</Alert>
      <label>Title<input required minLength={3} maxLength={200} value={form.title} onChange={set('title')} /></label>
      <label>Description<textarea required rows={4} maxLength={2000} value={form.description} onChange={set('description')} /></label>
      <div className="grid two">
        <label>Category
          <input list="cats" required value={form.category} onChange={set('category')} />
          <datalist id="cats">{CATEGORIES.map((c) => <option key={c} value={c} />)}</datalist>
        </label>
        <label>Venue<input required maxLength={300} value={form.location} onChange={set('location')} /></label>
        <label>Starts<input type="datetime-local" required value={form.startDate} onChange={set('startDate')} /></label>
        <label>Ends<input type="datetime-local" required value={form.endDate} onChange={set('endDate')} /></label>
        <label>Capacity (seats)<input type="number" min={1} max={100000} required value={form.capacity} onChange={set('capacity')} /></label>
        <label>Price per ticket (₹, 0 = free)<input type="number" min={0} step="0.01" required value={form.price} onChange={set('price')} /></label>
      </div>
      <div className="row gap">
        <button className="btn" disabled={busy}>{busy ? 'Saving…' : 'Save event'}</button>
        <button type="button" className="btn ghost" onClick={() => navigate(-1)}>Cancel</button>
      </div>
    </form>
  )
}
