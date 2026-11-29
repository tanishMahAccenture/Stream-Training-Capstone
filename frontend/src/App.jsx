import { Navigate, Route, Routes } from 'react-router'
import { useAuth } from './context/AuthContext'
import { getHomePath } from './api/session'
import ProtectedRoute from './components/ProtectedRoute'
import AppLayout from './components/AppLayout'
import LoginPage from './pages/LoginPage'
import RequestsPage from './pages/RequestsPage'
import NewRequestPage from './pages/NewRequestPage'
import RequestDetailPage from './pages/RequestDetailPage'
import DeleteRequestPage from './pages/DeleteRequestPage'
import ReopenRequestPage from './pages/ReopenRequestPage'
import SearchRequestsPage from './pages/SearchRequestsPage'
import ErrorPage from './pages/ErrorPage'

export default function App() {
  const { user } = useAuth()

  return (
    <Routes>
      <Route path="/login" element={<LoginPage />} />
      <Route element={<ProtectedRoute />}>
        <Route element={<AppLayout />}>
          <Route index element={<Navigate to={getHomePath(user?.roleName)} replace />} />
          <Route path="/requests/:id" element={<RequestDetailPage />} />
          <Route element={<ProtectedRoute roles={['User']} />}>
            <Route path="/requests" element={<RequestsPage />} />
            <Route path="/requests/new" element={<NewRequestPage />} />
            <Route path="/requests/:id/delete" element={<DeleteRequestPage />} />
            <Route path="/requests/:id/reopen" element={<ReopenRequestPage />} />
          </Route>
          <Route element={<ProtectedRoute roles={['Admin']} />}>
            <Route path="/admin/requests" element={<RequestsPage />} />
            <Route path="/admin/search" element={<SearchRequestsPage />} />
          </Route>
          <Route path="/forbidden" element={<ErrorPage forbidden />} />
          <Route path="*" element={<ErrorPage />} />
        </Route>
      </Route>
    </Routes>
  )
}
