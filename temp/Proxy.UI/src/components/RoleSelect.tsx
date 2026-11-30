import { Search } from 'lucide-react'
import { useState } from 'react'
import styles from './RoleSelect.module.css'

type Props = {
  roles: string[]
  selected: string[]
  onChange: (selected: string[]) => void
}

// A multi-select of roles with a search box that filters the list
function RoleSelect({ roles, selected, onChange }: Props) {
  const [search, setSearch] = useState('')
  const query = search.trim().toLowerCase()
  const matches = roles.filter((role) => role.toLowerCase().includes(query))

  function toggle(role: string, checked: boolean) {
    onChange(checked ? [...selected, role] : selected.filter((other) => other !== role))
  }

  return (
    <fieldset>
      <legend>Required roles</legend>
      <div className={styles.search}>
        <Search className={styles.searchIcon} aria-hidden />
        <input
          type="search"
          value={search}
          onChange={(event) => setSearch(event.target.value)}
          placeholder="Search roles"
          aria-label="Search roles"
          autoFocus
        />
      </div>
      {/* Listed so selections stay visible while the search hides them */}
      <p className={`hint ${styles.selected}`}>Selected: {selected.length ? selected.join(', ') : 'none'}</p>
      {matches.length ? (
        <ul className={styles.list}>
          {matches.map((role) => (
            <li key={role}>
              <label className={styles.role}>
                <input
                  type="checkbox"
                  checked={selected.includes(role)}
                  onChange={(event) => toggle(role, event.target.checked)}
                />
                {role}
              </label>
            </li>
          ))}
        </ul>
      ) : (
        <p className={`hint ${styles.empty}`}>No roles match "{search}".</p>
      )}
    </fieldset>
  )
}

export default RoleSelect
