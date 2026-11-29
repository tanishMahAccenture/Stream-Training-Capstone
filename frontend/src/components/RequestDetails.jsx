import { Link } from 'react-router'
import { useAuth } from '../context/AuthContext'
import { getHomePath } from '../api/session'
import { formatDate } from '../utils/formatDate'

export function StatusBadge({ status }) {
  return (
    <span className={`status-badge ${status === 1 ? 'status-open' : 'status-closed'}`}>
      <span aria-hidden="true" />{status === 1 ? 'New' : 'Closed'}
    </span>
  )
}

export function BackToRequests() {
  const { user } = useAuth()
  return <Link to={getHomePath(user.roleName)} className="btn btn-outline-secondary">Back to List</Link>
}

export default function RequestDetails({ request }) {
  return (
    <section className="panel request-details" aria-label="Request details">
      <div className="panel-heading">
        <div>
          <p className="eyebrow mb-2">REQUEST #{request.requestId}</p>
          <h2>{request.description}</h2>
        </div>
        <StatusBadge status={request.reqStatus} />
      </div>
      <dl className="details-grid">
        <div><dt>Requested By</dt><dd>{request.raisedBy}</dd></div>
        <div><dt>Creation Date</dt><dd>{formatDate(request.raisedOn)}</dd></div>
        <div className="details-wide"><dt>Details</dt><dd>{request.details}</dd></div>
        <div className="details-wide"><dt>Justification</dt><dd>{request.justification}</dd></div>
      </dl>
    </section>
  )
}
