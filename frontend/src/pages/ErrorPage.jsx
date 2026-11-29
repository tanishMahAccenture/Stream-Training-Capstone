import { useAuth } from '../context/AuthContext'
import { getHomePath } from '../api/session'
import { Link } from 'react-router'
import Icon from '../components/Icon'

export default function ErrorPage({ forbidden = false }) {
  const { user } = useAuth()
  return (
    <section className="panel error-page">
      <span className="empty-icon"><Icon name={forbidden ? 'shield' : 'search'} size={32} /></span>
      <p className="eyebrow">{forbidden ? '403 · ACCESS DENIED' : '404 · PAGE NOT FOUND'}</p>
      <h1>{forbidden ? 'This space isn’t available to you.' : 'Looks like we took a wrong turn.'}</h1>
      <p>{forbidden ? 'Your account does not have permission to use this page.' : 'The page may have moved, or the address might be incorrect.'}</p>
      <Link to={getHomePath(user.roleName)} className="btn btn-primary">Back to my workspace</Link>
    </section>
  )
}
