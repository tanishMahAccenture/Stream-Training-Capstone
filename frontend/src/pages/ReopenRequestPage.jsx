import { useState } from 'react'
import { useParams } from 'react-router'
import useRequest from '../hooks/useRequest'
import { reopenRequest } from '../api/serviceDeskApi'
import { getErrorMessage } from '../api/client'
import RequestDetails, { BackToRequests } from '../components/RequestDetails'
import PageHeader from '../components/PageHeader'
import { AlertMessage, LoadingState, SubmitButton } from '../components/Feedback'

export default function ReopenRequestPage() {
  const { id } = useParams()
  const { request, setRequest, loading, error } = useRequest(id)
  const [justification, setJustification] = useState('')
  const [fieldError, setFieldError] = useState('')
  const [actionError, setActionError] = useState('')
  const [busy, setBusy] = useState(false)
  const [success, setSuccess] = useState(false)

  async function handleReopen(event) {
    event.preventDefault()
    if (busy) return
    setActionError('')
    if (!justification.trim() || justification.length > 50) {
      setFieldError('Enter a justification with no more than 50 characters.')
      return
    }
    setFieldError('')
    setBusy(true)
    try {
      setRequest(await reopenRequest(request.requestId, justification.trim()))
      setSuccess(true)
    } catch (error) {
      setActionError(getErrorMessage(error))
    } finally {
      setBusy(false)
    }
  }

  return (
    <>
      <PageHeader eyebrow="LET’S TAKE ANOTHER LOOK" title="Re-Open Request"
        description="Still experiencing the issue? Let your IT team know what needs another look." />
      <AlertMessage>{error || actionError}</AlertMessage>
      {success && <AlertMessage type="success">Request #{id} was reopened successfully.</AlertMessage>}
      {loading && <LoadingState message="Loading request details…" />}
      {request && <RequestDetails request={request} />}
      {request && !success && request.reqStatus === 2 && (
        <section className="panel form-panel mt-4">
          <form onSubmit={handleReopen} noValidate>
            <div className="field-label-row">
              <label htmlFor="reopen-justification" className="form-label">Justification</label>
              <span className="character-count">{justification.length}/50</span>
            </div>
            <textarea id="reopen-justification" className={`form-control ${fieldError ? 'is-invalid' : ''}`}
              rows={3} value={justification} onChange={(event) => setJustification(event.target.value)}
              placeholder="Tell us why this request needs to be reopened." maxLength={50} required disabled={busy}
              aria-invalid={Boolean(fieldError)} aria-describedby={fieldError ? 'reopen-error' : undefined} />
            {fieldError && <div id="reopen-error" className="invalid-feedback">{fieldError}</div>}
            <div className="form-actions">
              <SubmitButton busy={busy} busyText="Reopening…">ReOpen Request</SubmitButton>
              {!busy && <BackToRequests />}
            </div>
          </form>
        </section>
      )}
      {request && !success && request.reqStatus !== 2 && (
        <AlertMessage type="info">Only a closed request can be reopened.</AlertMessage>
      )}
      {(success || error || (request && request.reqStatus !== 2)) && (
        <div className="form-actions"><BackToRequests /></div>
      )}
    </>
  )
}
