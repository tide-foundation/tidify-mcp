import { useState } from 'react'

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
      <input
        type="search"
        value={search}
        onChange={(event) => setSearch(event.target.value)}
        placeholder="Search roles"
        aria-label="Search roles"
        autoFocus
      />
      {/* Listed so selections stay visible while the search hides them */}
      <p>Selected: {selected.length ? selected.join(', ') : 'none'}</p>
      {matches.length ? (
        <ul>
          {matches.map((role) => (
            <li key={role}>
              <label>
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
        <p>No roles match "{search}".</p>
      )}
    </fieldset>
  )
}

export default RoleSelect
