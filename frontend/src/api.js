const TOKEN_KEY = 'ems_session'

export function loadSession() {
  try {
    const s = JSON.parse(localStorage.getItem(TOKEN_KEY))
    if (s && new Date(s.expiresAt) > new Date()) return s
  } catch { /* ignore corrupt storage */ }
  localStorage.removeItem(TOKEN_KEY)
  return null
}
export function saveSession(s) { localStorage.setItem(TOKEN_KEY, JSON.stringify(s)) }
export function clearSession() { localStorage.removeItem(TOKEN_KEY) }

function errorMessage(data, status) {
  if (!data) return `Request failed (${status})`
  if (typeof data === 'string') return data
  if (data.message) return data.message
  if (data.errors) return Object.values(data.errors).flat().join(' ')
  return data.title || `Request failed (${status})`
}

/** Small fetch wrapper: adds the JWT, parses JSON, throws Error(message) on failure. */
export async function api(path, { method = 'GET', body, blob = false } = {}) {
  const session = loadSession()
  const headers = {}
  if (body !== undefined) headers['Content-Type'] = 'application/json'
  if (session) headers.Authorization = `Bearer ${session.token}`

  const res = await fetch(`/api${path}`, {
    method,
    headers,
    body: body !== undefined ? JSON.stringify(body) : undefined,
  })

  if (res.status === 401 && session) {
    clearSession()
    window.dispatchEvent(new Event('ems:unauthorized'))
  }
  if (!res.ok) {
    let data = null
    try { data = await res.json() } catch { /* empty body */ }
    throw new Error(errorMessage(data, res.status))
  }
  if (blob) return res.blob()
  if (res.status === 204) return null
  return res.json()
}

// ---- date helpers: the API stores UTC without a "Z", so add it before parsing
export function toDate(s) {
  if (!s) return null
  return new Date(/Z$|[+-]\d\d:?\d\d$/.test(s) ? s : `${s}Z`)
}
export const fmtDateTime = (s) =>
  s ? toDate(s).toLocaleString([], { dateStyle: 'medium', timeStyle: 'short' }) : '—'
export const fmtDate = (s) => (s ? toDate(s).toLocaleDateString([], { dateStyle: 'medium' }) : '—')
export const fmtMoney = (n) => (n === 0 ? 'Free' : `₹${Number(n).toLocaleString('en-IN')}`)

/** value for <input type="datetime-local"> from an API date */
export function toInputValue(s) {
  const d = toDate(s)
  if (!d) return ''
  const pad = (n) => String(n).padStart(2, '0')
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())}T${pad(d.getHours())}:${pad(d.getMinutes())}`
}
/** API value (UTC ISO) from <input type="datetime-local"> */
export const fromInputValue = (v) => new Date(v).toISOString()

export const ROLES = { admin: 'Super Admin', organiser: 'Event Organiser', participant: 'Participant' }
