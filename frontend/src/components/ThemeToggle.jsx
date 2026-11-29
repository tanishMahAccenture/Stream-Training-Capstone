import { useTheme } from '../context/ThemeContext'
import Icon from './Icon'

export default function ThemeToggle() {
  const { theme, toggleTheme } = useTheme()
  return (
    <button type="button" className="theme-toggle" onClick={toggleTheme} role="switch" aria-checked={theme === 'dark'} aria-label="Dark theme">
      <Icon name={theme === 'dark' ? 'moon' : 'sun'} size={17} />
      <span>{theme === 'dark' ? 'Dark' : 'Light'}</span>
      <span className="theme-switch" aria-hidden="true"><span /></span>
    </button>
  )
}
