import { useState } from 'react'
import { Link } from 'react-router'
import { createRequest } from '../api/serviceDeskApi'
import { getErrorMessage } from '../api/client'
import PageHeader from '../components/PageHeader'
import { BackToRequests } from '../components/RequestDetails'
import { AlertMessage, SubmitButton } from '../components/Feedback'
import Icon from '../components/Icon'

const emptyForm = { description: '', details: '', justification: '' }
const fields = [
  { name: 'description', label: 'Description', limit: 50, placeholder: 'A short title for your issue', help: 'Give your request a clear, descriptive title.' },
  { name: 'details', label: 'Details', limit: 100, placeholder: 'What happened, and what were you trying to do?', help: 'A little context helps your IT team find the right solution.' },
  { name: 'justification', label: 'Justification', limit: 50, placeholder: 'How is this affecting your work?', help: 'Let us know why you need this resolved.' },
]

export default function NewRequestPage() {
  const [form, setForm] = useState(emptyForm)
  const [errors, setErrors] = useState({})
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const [created, setCreated] = useState(null)

  async function handleSave(event) {
    event.preventDefault()
    if (busy) return
    const nextErrors = {}
    for (const field of fields) {
      if (!form[field.name].trim()) nextErrors[field.name] = `${field.label} is required.`
      else if (form[field.name].length > field.limit) nextErrors[field.name] = `Use no more than ${field.limit} characters.`
    }
    setErrors(nextErrors)
    setError('')
    if (Object.keys(nextErrors).length) return
    setBusy(true)
    try {
      setCreated(await createRequest(form))
    } catch (error) {
      setError(getErrorMessage(error))
    } finally {
      setBusy(false)
    }
  }

  function startAnother() {
    setCreated(null)
    setForm(emptyForm)
    setErrors({})
    setError('')
  }

  const header = (
    <PageHeader eyebrow="LET?S GET IT SORTED" title="Raise New Request"
      description="Tell us what?s getting in your way. We?ll help you take the next step." />
  )

  if (created) {
    return (
      <>
        {header}
        <section className="panel success-panel" role="status">
          <span className="success-icon"><Icon name="check" size={32} /></span>
          <p className="eyebrow">YOU?RE ALL SET</p>
          <h2>Request #{created.requestId} is on its way.</h2>
          <p>Your IT team can now review <strong>{created.description}</strong>.</p>
          <div className="form-actions justify-content-center">
            <Link className="btn btn-primary" to={`/requests/${created.requestId}`}>View request</Link>
            <BackToRequests />
            <button type="button" className="btn btn-outline-secondary" onClick={startAnother}>Raise another request</button>
          </div>
        </section>
      </>
    )
  }

  return (
    <>
      {header}
      <div className="form-layout">
        <section className="panel form-panel">
          <div className="panel-heading">
            <div><h2>Request details</h2><p>All fields are required.</p></div>
            <span className="subtle-tag">New request</span>
          </div>
          <AlertMessage>{error}</AlertMessage>
          <form onSubmit={handleSave} noValidate>
            {fields.map((field) => (
              <RequestField key={field.name} field={field} value={form[field.name]}
                error={errors[field.name]} disabled={busy}
                onChange={(value) => setForm({ ...form, [field.name]: value })} />
            ))}
            <div className="form-actions">
              <SubmitButton busy={busy}>Save</SubmitButton>
              {!busy && <Link to="/requests" className="btn btn-outline-secondary">Cancel</Link>}
            </div>
          </form>
        </section>
        <aside className="form-aside">
          <span className="stat-icon tone-purple"><Icon name="spark" /></span>
          <h3>A good description goes a long way.</h3>
          <p>Keep it simple. Tell us what happened and how it affects your work.</p>
          <div className="aside-divider" />
          <h4>What happens next?</h4>
          <p>Your request starts as New. The IT team will review it and close it once it?s resolved.</p>
          <p>If the issue persists, you can re-open the request with a new justification.</p>
        </aside>
      </div>
    </>
  )
}

function RequestField({ field, value, onChange, error, disabled }) {
  const helpId = `${field.name}-help`
  const errorId = `${field.name}-error`
  const describedBy = error ? `${helpId} ${errorId}` : helpId

  return (
    <div className="mb-4">
      <div className="field-label-row">
        <label htmlFor={field.name} className="form-label">{field.label}</label>
        <span className="character-count">{value.length}/{field.limit}</span>
      </div>
      {field.name === 'description' ? (
        <input id={field.name} className={`form-control ${error ? 'is-invalid' : ''}`}
          value={value} onChange={(event) => onChange(event.target.value)} placeholder={field.placeholder}
          maxLength={field.limit} required disabled={disabled}
          aria-invalid={Boolean(error)} aria-describedby={describedBy} />
      ) : (
        <textarea id={field.name} className={`form-control ${error ? 'is-invalid' : ''}`}
          rows={field.name === 'details' ? 4 : 3} value={value} onChange={(event) => onChange(event.target.value)}
          placeholder={field.placeholder} maxLength={field.limit} required disabled={disabled}
          aria-invalid={Boolean(error)} aria-describedby={describedBy} />
      )}
      {error && <div id={errorId} className="invalid-feedback">{error}</div>}
      <div id={helpId} className="form-text">{field.help}</div>
    </div>
  )
}
