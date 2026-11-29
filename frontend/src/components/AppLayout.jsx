import { useEffect, useState } from 'react'
import { Link, NavLink, Outlet } from 'react-router'
import { useAuth } from '../context/AuthContext'
import { getHomePath } from '../api/session'
import Icon from './Icon'
import ThemeToggle from './ThemeToggle'

export default function AppLayout() {
  const { user, logout } = useAuth()
  const [menuOpen, setMenuOpen] = useState(false)
  const isAdmin = user.roleName === 'Admin'
  const home = getHomePath(user.roleName)

  useEffect(() => {
    if (!menuOpen) return
    document.querySelector('#workspace-navigation .sidebar-link')?.focus()
    function handleEscape(event) {
      if (event.key === 'Escape') {
        setMenuOpen(false)
        document.querySelector('.mobile-menu')?.focus()
      }
    }
    document.addEventListener('keydown', handleEscape)
    return () => document.removeEventListener('keydown', handleEscape)
  }, [menuOpen])

  function navItem(to, label, icon) {
    return (
      <NavLink to={to} end className={({ isActive }) => `sidebar-link ${isActive ? 'active' : ''}`}
        onClick={() => setMenuOpen(false)}>
        <Icon name={icon} /><span>{label}</span>
      </NavLink>
    )
  }

  return (
    <div className="app-shell">
      <a className="skip-link" href="#main-content">Skip to content</a>
      {menuOpen && <button className="sidebar-backdrop" aria-label="Close navigation" onClick={() => setMenuOpen(false)} />}
      <aside className={`app-sidebar ${menuOpen ? 'is-open' : ''}`} id="workspace-navigation" aria-label="Workspace navigation">
        <Link to={home} className="brand" onClick={() => setMenuOpen(false)}><span className="brand-mark"><Icon name="ticket" size={24} /></span><span>service<span className="brand-light">desk</span><small>IT SUPPORT, SIMPLIFIED</small></span></Link>
        <div className="workspace-label">WORKSPACE</div>
        <nav className="sidebar-nav">
          {navItem(home, 'View Service Requests', 'grid')}
          {isAdmin ? navItem('/admin/search', 'Search Requests', 'search') : navItem('/requests/new', 'Raise New Request', 'plus')}
        </nav>
        <div className="sidebar-note">
          <span className="sidebar-note-icon"><Icon name={isAdmin ? 'shield' : 'spark'} /></span>
          <h3>{isAdmin ? 'Make work flow again.' : 'A little help. A lot of progress.'}</h3>
          <p>{isAdmin ? 'Every resolved request helps someone get back to their best work.' : 'Your IT team is here to help you move past the interruptions.'}</p>
        </div>
        <div className="sidebar-account">
          <span className="avatar">{user.userName.slice(0, 2).toUpperCase()}</span>
          <div><strong>{user.userName}</strong><small>{isAdmin ? 'Administrator' : 'Employee'}</small></div>
          <button type="button" className="icon-button sidebar-logout" title="Logout" onClick={logout}>
            <Icon name="logout" /><span>Logout</span>
          </button>
        </div>
      </aside>
      <div className="app-body">
        <header className="app-topbar">
          <div className="d-flex align-items-center gap-3">
            <button type="button" className="icon-button mobile-menu" aria-label="Toggle navigation"
              aria-expanded={menuOpen} aria-controls="workspace-navigation" onClick={() => setMenuOpen(!menuOpen)}>
              <Icon name="menu" />
            </button>
            <span className="topbar-label">IT Service Desk <span>/</span> <strong>{isAdmin ? 'Admin workspace' : 'My workspace'}</strong></span>
          </div>
          <div className="d-flex align-items-center gap-3">
            <ThemeToggle />
            <span className="workspace-tag">{isAdmin ? 'Admin' : 'Employee'}</span>
          </div>
        </header>
        <main id="main-content" className="main-content"><Outlet /></main>
        <footer className="app-footer"><span>IT Service Desk Management</span><span>A better day at work starts here.</span></footer>
      </div>
    </div>
  )
}
