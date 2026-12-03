import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react'
import { api, clearSession, loadSession, saveSession, ROLES } from './api'

const AuthContext = createContext(null)

export function AuthProvider({ children }) {
  const [session, setSession] = useState(loadSession)

  const login = useCallback(async (email, password) => {
    const data = await api('/Auth/login', { method: 'POST', body: { email, password } })
    saveSession(data)
    setSession(data)
    return data
  }, [])

  const logout = useCallback(() => {
    clearSession()
    setSession(null)
  }, [])

  // token expired / rejected by the API -> log out
  useEffect(() => {
    const onUnauthorized = () => setSession(null)
    window.addEventListener('ems:unauthorized', onUnauthorized)
    return () => window.removeEventListener('ems:unauthorized', onUnauthorized)
  }, [])

  const updateName = useCallback((fullName) => {
    setSession((s) => {
      const next = { ...s, fullName }
      saveSession(next)
      return next
    })
  }, [])

  const value = useMemo(() => ({
    user: session,
    isAdmin: session?.role === ROLES.admin,
    isOrganiser: session?.role === ROLES.organiser,
    canManage: session?.role === ROLES.admin || session?.role === ROLES.organiser,
    login, logout, updateName,
  }), [session, login, logout, updateName])

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

// eslint-disable-next-line react-refresh/only-export-components
export const useAuth = () => useContext(AuthContext)
