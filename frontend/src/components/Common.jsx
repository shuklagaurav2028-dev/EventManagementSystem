import { Navigate, useLocation } from 'react-router-dom'
import { useAuth } from '../AuthContext'

export function Alert({ kind = 'error', children }) {
  if (!children) return null
  return <div className={`alert ${kind}`} role="alert">{children}</div>
}

export function Spinner({ text = 'Loading…' }) {
  return <p className="muted center pad">{text}</p>
}

const BADGE = {
  Published: 'green', Confirmed: 'green', Completed: 'blue',
  Draft: 'grey', Waitlisted: 'amber', Cancelled: 'red',
}
export function Badge({ children }) {
  return <span className={`badge ${BADGE[children] || 'grey'}`}>{children}</span>
}

/** Seats progress bar */
export function SeatBar({ booked, capacity }) {
  const pct = capacity ? Math.min(100, Math.round((booked / capacity) * 100)) : 0
  return (
    <div className="seatbar" title={`${booked} of ${capacity} seats booked`}>
      <div className={pct >= 100 ? 'full' : pct >= 80 ? 'warn' : ''} style={{ width: `${pct}%` }} />
    </div>
  )
}

export function Stat({ label, value, hint }) {
  return (
    <div className="card stat">
      <div className="stat-value">{value}</div>
      <div className="stat-label">{label}</div>
      {hint && <div className="muted small">{hint}</div>}
    </div>
  )
}

/** Route guard: must be logged in (and optionally have one of the roles). */
export function RequireAuth({ roles, children }) {
  const { user } = useAuth()
  const location = useLocation()
  if (!user) return <Navigate to="/login" state={{ from: location.pathname }} replace />
  if (roles && !roles.includes(user.role)) {
    return <div className="container"><Alert>You do not have permission to view this page.</Alert></div>
  }
  return children
}
