import { useState, type SubmitEvent } from 'react'
import type { Mcp } from './mcp.ts'
import Dialog from '../../components/Dialog.tsx'
import RoleSelect from '../../components/RoleSelect.tsx'

type Props = {
  mcp: Mcp
  roles: string[]
  onSave: (requiredRoles: string[]) => void
  onClose: () => void
  error?: string
}

// Mount it to open it, unmount it to close it: every open starts from the MCP's saved roles.
function ConfigureAccessDialog({ mcp, roles, onSave, onClose, error }: Props) {
  const [requiredRoles, setRequiredRoles] = useState(mcp.requiredRoles)

  function onSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    onSave(requiredRoles)
  }

  return (
    <Dialog title={`Configure access: ${mcp.name}`} error={error} onClose={onClose}>
      <form onSubmit={onSubmit}>
        <RoleSelect roles={roles} selected={requiredRoles} onChange={setRequiredRoles} />
        <p>
          <button type="button" onClick={onClose}>
            Cancel
          </button>{' '}
          <button type="submit">Save</button>
        </p>
      </form>
    </Dialog>
  )
}

export default ConfigureAccessDialog
