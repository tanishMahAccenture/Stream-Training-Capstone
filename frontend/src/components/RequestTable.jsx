import { Link } from 'react-router'
import { StatusBadge } from './RequestDetails'
import { formatDate } from '../utils/formatDate'
import { EmptyState } from './Feedback'

export default function RequestTable({ requests, isAdmin = false, closingId, onClose, filtered = false, showDetails = false }) {
  if (requests.length === 0) {
    return (
      <EmptyState title={filtered ? 'No matching requests' : 'Nothing in the queue yet'}>
        {filtered ? 'Try another status or username to find what you need.' : 'New service requests will appear here.'}
      </EmptyState>
    )
  }

  return (
    <div className="table-responsive">
      <table className="table request-table align-middle mb-0" aria-label="Service requests and available actions">
        <thead>
          <tr>
            <th scope="col">Request ID</th>
            <th scope="col">Description</th>
            {showDetails && <th scope="col">Details</th>}
            <th scope="col">Requested By</th>
            <th scope="col">Creation Date</th>
            <th scope="col">Request Status</th>
            <th scope="col" className="text-end">Actions</th>
          </tr>
        </thead>
        <tbody>
          {requests.map((request) => (
            <tr key={request.requestId}>
              <td className="request-id">{request.requestId}</td>
              <td>
                <Link className="request-title" to={`/requests/${request.requestId}`}>{request.description}</Link>
              </td>
              {showDetails && <td className="request-text">{request.details}</td>}
              <td><span className="person-label">{request.raisedBy}</span></td>
              <td className="date-cell">{formatDate(request.raisedOn)}</td>
              <td><StatusBadge status={request.reqStatus} /></td>
              <td>
                <div className="row-actions">
                  <Link to={`/requests/${request.requestId}`} className="table-action">View</Link>
                  {isAdmin && request.reqStatus === 1 && (
                    <button type="button" className="table-action" disabled={closingId != null}
                      onClick={() => onClose(request.requestId)}>
                      {closingId === request.requestId ? 'Closing?' : 'Close Request'}
                    </button>
                  )}
                  {!isAdmin && (
                    <>
                      {request.reqStatus === 2 && (
                        <Link to={`/requests/${request.requestId}/reopen`} className="table-action">Re-Open</Link>
                      )}
                      <Link to={`/requests/${request.requestId}/delete`} className="table-action action-danger">Delete</Link>
                    </>
                  )}
                </div>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}
