import { useState } from 'react'
import { useParams } from 'react-router'
import useRequest from '../hooks/useRequest'
import { deleteRequest } from '../api/serviceDeskApi'
import { getErrorMessage } from '../api/client'
import RequestDetails, { BackToRequests } from '../components/RequestDetails'
import PageHeader from '../components/PageHeader'
import { AlertMessage, LoadingState } from '../components/Feedback'

export default function DeleteRequestPage() {
  const { id } = useParams()
  const { request, loading, error } = useRequest(id)
  const [busy, setBusy] = useState(false)
  const [deleted, setDeleted] = useState(false)
  const [actionError, setActionError] = useState('')

  async function handleDelete() {
    if (busy || deleted) return
    setActionError('')
    setBusy(true)
    try {
      await deleteRequest(request.requestId)
      setDeleted(true)
    } catch (error) {
      setActionError(getErrorMessage(error))
    } finally {
      setBusy(false)
    }
  }

  return (
    <>
      <PageHeader eyebrow="REVIEW BEFORE YOU DELETE" title="Are you sure you want to delete this?"
        description="Check the details below before removing this request." />
      <AlertMessage>{error || actionError}</AlertMessage>
      {deleted && <AlertMessage type="success">Request #{id} was deleted successfully.</AlertMessage>}
      {loading && <LoadingState message="Loading request details?" />}
      {request && <RequestDetails request={request} />}
      {request && !deleted && (
        <div className="alert alert-warning mt-4">This permanently deletes the request. You won?t be able to restore it.</div>
      )}
      <div className="form-actions">
        {request && !deleted && (
          <button type="button" className="btn btn-danger" disabled={busy} onClick={handleDelete}>
            {busy ? 'Deleting?' : 'Delete Request'}
          </button>
        )}
        {!busy && <BackToRequests />}
      </div>
    </>
  )
}
