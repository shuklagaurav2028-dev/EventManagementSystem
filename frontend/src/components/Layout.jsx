
import { useEffect, useState } from 'react'
import { Link, NavLink, Outlet, useNavigate } from 'react-router-dom'
import { api } from '../api'
import { useAuth } from '../AuthContext'

function NotificationBell() {
  const [count, setCount] = useState(0)

  useEffect(() => {
    let alive = true

    const load = () => {
      api('/Notification/unread-count')
        .then((data) => {
          if (alive) setCount(data.count)
        })
        .catch(() => {})
    }

    load()
    const intervalId = setInterval(load, 30000)

    return () => {
      alive = false
      clearInterval(intervalId)
    }
  }, [])

  return (
    <NavLink to="/notifications" className="bell" title="Notifications">
      🔔
      {count > 0 && <span className="bubble">{count}</span>}
    </NavLink>
  )
}

export default function Layout() {
  const { user, isAdmin, canManage, logout } = useAuth()
  const navigate = useNavigate()

  const handleLogout = () => {
    logout()
    navigate('/login')
  }

  return (
    <>
      <header className="topbar">
        <div className="container topbar-inner">

          <Link to="/" className="brand" aria-label="PrePlace home">
            🎓 PrePlace
          </Link>

          <nav aria-label="Main navigation">
            <NavLink to="/" end>
              Events
            </NavLink>

            {user && (
              <NavLink to="/my-bookings">
                My bookings
              </NavLink>
            )}

            {canManage && (
              <NavLink to="/organiser/events">
                Manage events
              </NavLink>
            )}

            {canManage && (
              <NavLink to="/dashboard">
                Dashboard
              </NavLink>
            )}

            {isAdmin && (
              <NavLink to="/admin/users">
                Users
              </NavLink>
            )}
          </nav>

          <div className="right">
            {user ? (
              <>
                <NotificationBell />

                <Link to="/profile" className="who" title={user.role}>
                  {user.fullName}
                  <small>{user.role}</small>
                </Link>

                <button
                  type="button"
                  className="btn ghost"
                  onClick={handleLogout}
                >
                  Logout
                </button>
              </>
            ) : (
              <>
                <Link className="btn ghost" to="/login">
                  Login
                </Link>

                <Link className="btn" to="/register">
                  Register
                </Link>
              </>
            )}
          </div>

        </div>
      </header>

      <main className="container page">
        <Outlet />
      </main>

      <footer className="footer">
        PrePlace · Event Management System
      </footer>
    </>
  )
}
