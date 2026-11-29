import { useState } from 'react'
import { Navigate, useNavigate } from 'react-router'
import { useAuth } from '../context/AuthContext'
import { getHomePath, isValidSession } from '../api/session'
import { getErrorMessage } from '../api/client'
import { AlertMessage, SubmitButton } from '../components/Feedback'
import ThemeToggle from '../components/ThemeToggle'
import Icon from '../components/Icon'

export default function LoginPage() {
  const { login, session, notice } = useAuth()
  const navigate = useNavigate()
  const [userName, setUserName] = useState('')
  const [password, setPassword] = useState('')
  const [showPassword, setShowPassword] = useState(false)
  const [errors, setErrors] = useState({})
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)

  if (isValidSession(session)) return <Navigate to={getHomePath(session.user.roleName)} replace />

  async function handleSubmit(event) {
    event.preventDefault()
    if (busy) return
    const nextErrors = {}
    if (!userName.trim() || userName.trim().length > 20) nextErrors.userName = 'Enter your username (up to 20 characters).'
    if (password.length < 8 || password.length > 20 || !password.trim()) nextErrors.password = 'Enter your password (8–20 characters).'
    setErrors(nextErrors)
    setError('')
    if (Object.keys(nextErrors).length) return
    setBusy(true)
    try {
      const result = await login({ userName: userName.trim(), password })
      navigate(getHomePath(result.user.roleName), { replace: true })
    } catch (error) {
      setError(getErrorMessage(error))
    } finally {
      setBusy(false)
    }
  }

  return (
    <div className="login-page">
      <section className="login-story" aria-label="About IT Service Desk">
        <div className="brand login-brand"><span className="brand-mark"><Icon name="ticket" size={25} /></span><span>service<span className="brand-light">desk</span><small>IT SUPPORT, SIMPLIFIED</small></span></div>
        <div className="login-story-copy">
          <span className="story-tag"><span /> A BETTER DAY AT WORK</span>
          <h1>Less friction.<br />More <span>flow.</span></h1>
          <p>A little IT support can make a big difference. Get help, track progress, and get back to what you do best.</p>
          <div className="workflow-illustration" aria-hidden="true">
            <div className="workflow-line" />
            <div className="workflow-card"><span className="workflow-icon"><Icon name="plus" /></span><div><strong>Raise it.</strong><small>Tell us what’s in the way.</small></div><span className="workflow-number">01</span></div>
            <div className="workflow-card"><span className="workflow-icon"><Icon name="clock" /></span><div><strong>Track it.</strong><small>Know where things stand.</small></div><span className="workflow-number">02</span></div>
            <div className="workflow-card"><span className="workflow-icon"><Icon name="check" /></span><div><strong>Keep moving.</strong><small>We’ll help you find a resolution.</small></div><span className="workflow-number">03</span></div>
          </div>
        </div>
        <p className="login-story-footer"><Icon name="shield" size={16} /> Your workspace. Your support team.</p>
      </section>
      <section className="login-form-side">
        <div className="login-theme"><ThemeToggle /></div>
        <div className="login-form-container">
          <span className="login-welcome-icon"><Icon name="ticket" size={28} /></span>
          <p className="eyebrow">WELCOME TO YOUR WORKSPACE</p>
          <h2>USER LOGIN</h2>
          <p className="login-subtitle">Log in to manage your service requests.</p>
          {!error && <AlertMessage type="info">{notice}</AlertMessage>}
          <AlertMessage>{error}</AlertMessage>
          <form onSubmit={handleSubmit} noValidate>
            <div className="mb-4">
              <label htmlFor="username" className="form-label">EmailId</label>
              <input id="username" name="username" autoComplete="username" className={`form-control ${errors.userName ? 'is-invalid' : ''}`} placeholder="Enter your username" value={userName} onChange={(event) => setUserName(event.target.value)} maxLength={20} required disabled={busy} aria-invalid={Boolean(errors.userName)} aria-describedby={errors.userName ? 'username-error' : undefined} />
              {errors.userName && <div id="username-error" className="invalid-feedback">{errors.userName}</div>}
            </div>
            <div className="mb-4">
              <label htmlFor="password" className="form-label">Password</label>
              <div className="password-field">
                <input id="password" name="password" type={showPassword ? 'text' : 'password'} autoComplete="current-password" className={`form-control ${errors.password ? 'is-invalid' : ''}`} placeholder="Enter your password" value={password} onChange={(event) => setPassword(event.target.value)} minLength={8} maxLength={20} required disabled={busy} aria-invalid={Boolean(errors.password)} aria-describedby={errors.password ? 'password-error' : undefined} />
                <button type="button" onClick={() => setShowPassword(!showPassword)} className="password-toggle" aria-label={showPassword ? 'Hide password' : 'Show password'}>{showPassword ? 'Hide' : 'Show'}</button>
              </div>
              {errors.password && <div id="password-error" className="invalid-feedback d-block">{errors.password}</div>}
            </div>
            <SubmitButton busy={busy} busyText="Logging in…" className="btn-primary w-100 login-submit">LOGIN</SubmitButton>
          </form>
          <p className="login-help">Need an account? Contact your IT administrator.</p>
          {import.meta.env.DEV && <details className="demo-accounts"><summary>Trying the capstone demo?</summary><div><p>Use one of these local demo accounts.</p><dl><div><dt>admin</dt><dd>AdminPass123!</dd></div><div><dt>employee1 / employee2</dt><dd>EmployeePass123!</dd></div></dl></div></details>}
        </div>
        <p className="login-copyright">IT Service Desk Management <span>·</span> A little support goes a long way.</p>
      </section>
    </div>
  )
}
