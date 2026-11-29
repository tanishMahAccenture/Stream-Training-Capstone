import { useEffect, useLayoutEffect, useState } from 'react'
import { useNavigate } from 'react-router'
import { api } from '../api/client'
import { authenticate } from '../api/serviceDeskApi'
import { clearSession, readSession, saveSession } from '../api/session'
import { AuthContext } from './AuthContext'

export default function AuthProvider({ children }) {
  const [session, setSession] = useState(readSession)
  const [notice, setNotice] = useState('')
  const navigate = useNavigate()

  // Install the handler before page effects can start their first API requests.
  useLayoutEffect(() => {
    function expireSession() {
      clearSession()
      setNotice('Your session has expired. Please log in again.')
      setSession(null)
      navigate('/login', { replace: true })
    }

    const interceptor = api.interceptors.response.use(
      (response) => response,
      (error) => {
        if (error.response?.status === 401 && error.config?.url !== '/Authenticate') expireSession()
        return Promise.reject(error)
      },
    )
    return () => api.interceptors.response.eject(interceptor)
  }, [navigate])

  useEffect(() => {
    if (!session) return
    const remaining = Date.parse(session.expiresAtUtc) - Date.now()
    const timer = window.setTimeout(() => {
      clearSession()
      setNotice('Your session has expired. Please log in again.')
      setSession(null)
      navigate('/login', { replace: true })
    }, Math.max(0, remaining))
    return () => window.clearTimeout(timer)
  }, [session, navigate])

  async function login(credentials) {
    const result = await authenticate(credentials)
    saveSession(result)
    setNotice('')
    setSession(result)
    return result
  }

  function logout() {
    clearSession()
    setNotice('')
    setSession(null)
    navigate('/login', { replace: true })
  }

  return <AuthContext.Provider value={{ session, user: session?.user, notice, login, logout }}>{children}</AuthContext.Provider>
}
