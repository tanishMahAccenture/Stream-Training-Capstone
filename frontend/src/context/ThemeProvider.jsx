import { useState } from 'react'
import { ThemeContext } from './ThemeContext'
import { applyTheme, saveTheme } from './theme'

export default function ThemeProvider({ children }) {
  const [theme, setTheme] = useState(document.documentElement.dataset.bsTheme)

  function toggleTheme() {
    const nextTheme = theme === 'light' ? 'dark' : 'light'
    setTheme(nextTheme)
    applyTheme(nextTheme)
    saveTheme(nextTheme)
  }

  return <ThemeContext.Provider value={{ theme, toggleTheme }}>{children}</ThemeContext.Provider>
}
