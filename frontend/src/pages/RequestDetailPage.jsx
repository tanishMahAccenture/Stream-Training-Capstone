import { Link, useParams } from 'react-router'
import { useAuth } from '../context/AuthContext'
import useRequest from '../hooks/useRequest'
import RequestDetails, { BackToRequests } from '../components/RequestDetails'
import PageHeader from '../components/PageHeader'
import { AlertMessage, LoadingState } from '../components/Feedback'

export default function RequestDetailPage() {
  const { id } = useParams()
  const { user } = useAuth()
  const { request, loading, error, reload } = useRequest(id)

  return (
    <>
      <PageHeader eyebrow="THE FULL PICTURE" title="Request Details"
        description="Everything you need to know about this service request." />
      <AlertMessage>{error}</AlertMessage>
      {loading && <LoadingState message="Loading request details…" />}
      {request && <RequestDetails request={request} />}
      <div className="form-actions">
        <BackToRequests />
        {error && <button type="button" className="btn btn-outline-secondary" onClick={reload}>Refresh</button>}
        {request && user.roleName === 'User' && (
          <>
            {request.reqStatus === 2 && <Link to={`/requests/${id}/reopen`} className="btn btn-primary">Re-Open</Link>}
            <Link to={`/requests/${id}/delete`} className="btn btn-outline-danger">Delete</Link>
          </>
        )}
      </div>
    </>
  )
}
