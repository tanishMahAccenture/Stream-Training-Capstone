import Icon from './Icon'

export function AlertMessage({ children, type = 'danger' }) {
  if (!children) return null
  return <div className={`alert alert-${type}`} role={type === 'danger' ? 'alert' : 'status'}>{children}</div>
}

export function LoadingState({ message = 'Loading your requests…' }) {
  return <div className="loading-state" role="status"><span className="spinner-border spinner-border-sm" aria-hidden="true" /><span>{message}</span></div>
}

export function EmptyState({ title = 'No requests yet', children, action }) {
  return <div className="empty-state"><span className="empty-icon"><Icon name="ticket" size={28} /></span><h3>{title}</h3><p>{children}</p>{action}</div>
}

export function SubmitButton({ busy, children, busyText = 'Saving…', className = 'btn-primary', disabled = false }) {
  return <button type="submit" className={`btn ${className}`} disabled={busy || disabled}>{busy && <span className="spinner-border spinner-border-sm me-2" aria-hidden="true" />}{busy ? busyText : children}</button>
}
