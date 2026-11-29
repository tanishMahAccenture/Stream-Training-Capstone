import { Navigate, Outlet } from 'react-router'
import { useAuth } from '../context/AuthContext'
import { isValidSession } from '../api/session'

export default function ProtectedRoute({ roles }) {
  const { session } = useAuth()
  if (!isValidSession(session)) return <Navigate to="/login" replace />
  if (roles && !roles.includes(session.user.roleName)) return <Navigate to="/forbidden" replace />
  return <Outlet />
}
