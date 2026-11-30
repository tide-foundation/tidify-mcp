import { NavLink } from 'react-router'
import logo from '../assets/tide-logo_white.svg'
import styles from './AppHeader.module.css'

const tabs = [
  { to: '/mcps', label: 'MCPs' },
  { to: '/admin', label: 'Admin' },
]

// The app's top bar: the Tide wordmark and the section tabs (guide 3.5, 8.2). NavLink marks the current tab with aria-current.
function AppHeader() {
  return (
    <header className={styles.header}>
      <img className={styles.wordmark} src={logo} alt="Tide" />
      <nav className={styles.tabs} aria-label="Sections">
        {tabs.map((tab) => (
          <NavLink key={tab.to} to={tab.to}>
            {tab.label}
          </NavLink>
        ))}
      </nav>
    </header>
  )
}

export default AppHeader
