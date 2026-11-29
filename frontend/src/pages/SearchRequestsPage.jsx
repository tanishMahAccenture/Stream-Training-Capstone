import { useEffect, useRef, useState } from 'react'
import { closeRequest, getUserRequests } from '../api/serviceDeskApi'
import { getErrorMessage } from '../api/client'
import PageHeader from '../components/PageHeader'
import RequestTable from '../components/RequestTable'
import { AlertMessage, LoadingState, SubmitButton } from '../components/Feedback'
import Icon from '../components/Icon'

export default function SearchRequestsPage() {
  const [userName, setUserName] = useState('')
  const [searchedName, setSearchedName] = useState('')
  const [requests, setRequests] = useState(null)
  const [error, setError] = useState('')
  const [success, setSuccess] = useState('')
  const [busy, setBusy] = useState(false)
  const [closingId, setClosingId] = useState(null)
  const controllerRef = useRef(null)

  useEffect(() => () => controllerRef.current?.abort(), [])

  async function handleSearch(event) {
    event.preventDefault()
    if (busy || closingId !== null) return
    setError('')
    setSuccess('')
    setRequests(null)
    if (!userName.trim() || userName.trim().length > 20) {
      setError('Enter a username with no more than 20 characters.')
      return
    }
    setBusy(true)
    setSearchedName(userName.trim())
    const controller = new AbortController()
    controllerRef.current = controller
    try {
      const result = await getUserRequests(userName.trim(), controller.signal)
      if (!controller.signal.aborted) setRequests(result)
    } catch (error) {
      if (!controller.signal.aborted) setError(getErrorMessage(error))
    } finally {
      if (!controller.signal.aborted) setBusy(false)
    }
  }

  async function handleClose(id) {
    if (closingId !== null) return
    setClosingId(id)
    setError('')
    setSuccess('')
    try {
      await closeRequest(id)
      setRequests(await getUserRequests(searchedName))
      setSuccess(`Request #${id} was closed successfully.`)
    } catch (error) {
      setError(getErrorMessage(error))
    } finally {
      setClosingId(null)
    }
  }

  return (
    <>
      <PageHeader eyebrow="FIND WHAT MATTERS" title="Search Requests" description="Look up an employee’s requests and see where you can help." />
      <section className="panel search-panel">
        <span className="stat-icon tone-purple"><Icon name="search" size={24} /></span>
        <div className="search-panel-content">
          <h2>Find requests by employee</h2>
          <p>Enter the exact username. Usernames are case-sensitive.</p>
          <form onSubmit={handleSearch} className="search-form" noValidate>
            <div className="flex-grow-1">
              <label htmlFor="search-username" className="form-label">Enter the Requester Name:</label>
              <input id="search-username" className="form-control" placeholder="e.g. employee1" value={userName} onChange={(event) => { setUserName(event.target.value); setRequests(null) }} maxLength={20} required disabled={busy || closingId !== null} />
            </div>
            <SubmitButton busy={busy} busyText="Searching…" disabled={closingId !== null}>Search</SubmitButton>
          </form>
        </div>
      </section>
      <AlertMessage>{error}</AlertMessage>
      <AlertMessage type="success">{success}</AlertMessage>
      {busy && <LoadingState message="Finding matching requests…" />}
      {requests !== null && (
        <section className="panel request-list-panel">
          <div className="list-heading">
            <div><h2>Results for {searchedName}</h2><p>{requests.length} {requests.length === 1 ? 'request found' : 'requests found'}</p></div>
          </div>
          <RequestTable requests={requests} isAdmin closingId={closingId} onClose={handleClose} filtered showDetails />
        </section>
      )}
    </>
  )
}
