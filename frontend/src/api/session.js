const sessionKey = 'service-desk-session'
let currentSession = null

export function isValidSession(session) {
  return Boolean(
    session?.accessToken &&
    session?.user?.userName &&
    ['Admin', 'User'].includes(session.user.roleName) &&
    Date.parse(session.expiresAtUtc) > Date.now(),
  )
}

export function readSession() {
  try {
    const session = currentSession || JSON.parse(sessionStorage.getItem(sessionKey))
    if (isValidSession(session)) {
      currentSession = session
      return session
    }
  } catch {
    // A missing or unreadable saved session simply means the user needs to log in.
  }
  clearSession()
  return null
}

export function saveSession(session) {
  currentSession = session
  try {
    sessionStorage.setItem(sessionKey, JSON.stringify(session))
  } catch {
    // Sign-in still works in memory if browser storage is blocked.
  }
}

export function clearSession() {
  currentSession = null
  try {
    sessionStorage.removeItem(sessionKey)
  } catch {
    // Nothing else is needed when storage is unavailable.
  }
}

export function getHomePath(roleName) {
  return roleName === 'Admin' ? '/admin/requests' : '/requests'
}
