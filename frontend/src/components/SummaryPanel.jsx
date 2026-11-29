import { useEffect, useRef, useState } from 'react'
import { getSummary } from '../api/serviceDeskApi'
import { getErrorMessage } from '../api/client'
import { AlertMessage, SubmitButton } from './Feedback'
import Icon from './Icon'

export default function SummaryPanel({ version }) {
  const [userName, setUserName] = useState('')
  const [result, setResult] = useState(null)
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const controllerRef = useRef(null)

  useEffect(() => () => controllerRef.current?.abort(), [])

  async function handleGenerate(event) {
    event.preventDefault()
    if (busy) return
    setResult(null)
    setError('')
    if (!userName.trim() || userName.trim().length > 20) {
      setError('Enter a username with no more than 20 characters.')
      return
    }
    setBusy(true)
    const controller = new AbortController()
    controllerRef.current = controller
    try {
      const summary = await getSummary(userName.trim(), controller.signal)
      if (!controller.signal.aborted) setResult({ summary, version })
    } catch (error) {
      if (!controller.signal.aborted) setError(getErrorMessage(error))
    } finally {
      if (!controller.signal.aborted) setBusy(false)
    }
  }

  const summary = result?.version === version ? result.summary : null

  return (
    <section className="panel summary-panel">
      <div className="summary-intro">
        <span className="stat-icon tone-purple"><Icon name="spark" size={23} /></span>
        <div>
          <span className="eyebrow">A LITTLE MORE CLARITY</span>
          <h2>See the bigger picture.</h2>
          <p>Turn an employee?s requests into a useful summary and practical next steps.</p>
        </div>
      </div>
      <form className="summary-form" onSubmit={handleGenerate} noValidate>
        <div className="flex-grow-1">
          <label className="form-label" htmlFor="summary-username">User Name</label>
          <input id="summary-username" className="form-control" placeholder="e.g. employee1" value={userName}
            onChange={(event) => { setUserName(event.target.value); setResult(null) }}
            maxLength={20} required disabled={busy} />
        </div>
        <SubmitButton busy={busy} busyText="Generating summary?">Generate AI Agent Summary</SubmitButton>
      </form>
      <AlertMessage>{error}</AlertMessage>
      {busy && <p className="text-secondary small" role="status">This may take up to a minute. You can keep this page open while we prepare it.</p>}
      {summary && (
        <div className="summary-result">
          <h3>Request summary <span>? {summary.userName}</span></h3>
          <div className="table-responsive">
            <table className="table summary-table mb-0" aria-label={`AI Agent request summary for ${summary.userName}`}>
              <tbody>
                <tr><th scope="row">Total Requests</th><td>{summary.totalRequests}</td></tr>
                <tr><th scope="row">Open Requests</th><td>{summary.openRequests}</td></tr>
                <tr><th scope="row">Close Requests</th><td>{summary.closedRequests}</td></tr>
                <tr><th scope="row">Common Issues</th><td><SummaryList items={summary.commonIssues} /></td></tr>
                <tr><th scope="row">Overall Summary</th><td>{summary.overallSummary}</td></tr>
                <tr><th scope="row">Recommended Next Actions</th><td><SummaryList items={summary.recommendedNextActions} /></td></tr>
              </tbody>
            </table>
          </div>
        </div>
      )}
    </section>
  )
}

function SummaryList({ items }) {
  if (!items?.length) return <span className="text-secondary">None reported.</span>
  return <ul className="mb-0 ps-3">{items.map((item, index) => <li key={index}>{item}</li>)}</ul>
}
