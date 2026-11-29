import { useEffect, useState } from 'react'
import { Link } from 'react-router'
import { useAuth } from '../context/AuthContext'
import { closeRequest, getAllRequests, getUserRequests } from '../api/serviceDeskApi'
import { getErrorMessage } from '../api/client'
import PageHeader from '../components/PageHeader'
import RequestStats from '../components/RequestStats'
import RequestTable from '../components/RequestTable'
import SummaryPanel from '../components/SummaryPanel'
import { AlertMessage, LoadingState } from '../components/Feedback'
import Icon from '../components/Icon'

export default function RequestsPage() {
  const { user } = useAuth()
  const isAdmin = user.roleName === 'Admin'
  const [requests, setRequests] = useState([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const [actionError, setActionError] = useState('')
  const [success, setSuccess] = useState('')
  const [status, setStatus] = useState('all')
  const [closingId, setClosingId] = useState(null)
  const [version, setVersion] = useState(0)

  useEffect(() => {
    const controller = new AbortController()
    async function load() {
      setLoading(true)
      setError('')
      try {
        const result = isAdmin ? await getAllRequests(controller.signal) : await getUserRequests(user.userName, controller.signal)
        if (!controller.signal.aborted) setRequests(result)
      } catch (error) {
        if (!controller.signal.aborted) setError(getErrorMessage(error))
      } finally {
        if (!controller.signal.aborted) setLoading(false)
      }
    }
    load()
    return () => controller.abort()
  }, [isAdmin, user.userName, version])

  async function handleClose(id) {
    if (closingId !== null) return
    setClosingId(id)
    setActionError('')
    setSuccess('')
    try {
      await closeRequest(id)
      setSuccess(`Request #${id} was closed successfully.`)
      setVersion((value) => value + 1)
    } catch (error) {
      setActionError(getErrorMessage(error))
    } finally {
      setClosingId(null)
    }
  }

  const visibleRequests = requests.filter((request) => status === 'all' || request.reqStatus === Number(status))

  return (
    <>
      <PageHeader eyebrow={`Welcome ${user.userName}`} title="View Service Requests" description={isAdmin ? 'A clear view of the issues your team can help resolve.' : 'A little visibility makes all the difference. Here’s where your requests stand.'}>
        {!isAdmin && <Link className="btn btn-primary" to="/requests/new"><Icon name="plus" size={18} />Raise New Request</Link>}
      </PageHeader>
      <AlertMessage type="success">{success}</AlertMessage>
      <AlertMessage>{actionError}</AlertMessage>
      {!loading && !error && <RequestStats requests={requests} />}
      <section className="panel request-list-panel">
        <div className="list-heading">
          <div><h2>{isAdmin ? 'All service requests' : 'Your service requests'}</h2><p>{isAdmin ? 'Small issues. Real people. One place to help.' : 'Everything you’ve raised, all in one place.'}</p></div>
          <div className="list-tools">
            <label htmlFor="status-filter" className="visually-hidden">Filter by status</label>
            <select id="status-filter" className="form-select" value={status} onChange={(event) => setStatus(event.target.value)}><option value="all">All statuses</option><option value="1">New</option><option value="2">Closed</option></select>
            <button type="button" className="icon-button refresh-button" aria-label="Refresh requests" title="Refresh requests" disabled={loading || closingId !== null} onClick={() => setVersion((value) => value + 1)}><Icon name="refresh" size={18} /></button>
          </div>
        </div>
        {loading && <LoadingState />}
        {!loading && error && (
          <div className="panel-feedback">
            <AlertMessage>{error}</AlertMessage>
            <button className="btn btn-outline-secondary" onClick={() => setVersion((value) => value + 1)}>Try again</button>
          </div>
        )}
        {!loading && !error && (
          <>
            <RequestTable requests={visibleRequests} isAdmin={isAdmin} closingId={closingId}
              onClose={handleClose} filtered={status !== 'all'} />
            <div className="list-footer">
              <span>{visibleRequests.length} {visibleRequests.length === 1 ? 'request' : 'requests'}{status !== 'all' ? ` · ${status === '1' ? 'New' : 'Closed'}` : ''}</span>
              <span>{isAdmin ? 'Help your team get back to their day.' : 'Your IT team is here to help.'}</span>
            </div>
          </>
        )}
      </section>
      {isAdmin ? <SummaryPanel version={version} /> : (
        <div className="help-strip">
          <span className="help-strip-icon"><Icon name="spark" /></span>
          <div><strong>Something else getting in your way?</strong><p>Tell us what’s happening and your IT team will take it from there.</p></div>
          <Link to="/requests/new">Raise New Request</Link>
        </div>
      )}
    </>
  )
}
