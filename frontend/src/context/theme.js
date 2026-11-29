const themeKey = 'service-desk-theme'

export function getInitialTheme() {
  try {
    const saved = localStorage.getItem(themeKey)
    if (saved === 'light' || saved === 'dark') return saved
  } catch {
    // Use the device preference when storage is blocked.
  }
  return window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light'
}

export function applyTheme(theme) {
  document.documentElement.dataset.bsTheme = theme
  document.documentElement.style.colorScheme = theme
}

export function saveTheme(theme) {
  try {
    localStorage.setItem(themeKey, theme)
  } catch {
    // The toggle still works for the current page without persistent storage.
  }
}
