import { Plus } from 'lucide-react'
import { useEffect, useState } from 'react'
import { useSearchParams } from 'react-router'
import { addMcp, authorizeUrl, listMcps, setRequiredRoles } from '../../api/mcps.ts'
import Callout from '../../components/Callout.tsx'
import AddMcpDialog from './AddMcpDialog/AddMcpDialog.tsx'
import ConfigureAccessDialog from './ConfigureAccessDialog.tsx'
import type { Mcp, NewMcp } from './mcp.ts'
import McpTable from './McpTable.tsx'

// Placeholder roles until they come from Proxy.Server
const exampleRoles = ['admin', 'developer', 'support', 'viewer']

function McpsPage() {
  // Undefined until the first load finishes
  const [mcps, setMcps] = useState<Mcp[]>()
  const [searchParams, setSearchParams] = useSearchParams()
  // A failed sign-in comes back as ?authError=<message>
  const [error, setError] = useState(() => {
    const authError = searchParams.get('authError')
    return authError ? `Couldn't sign in: ${authError}` : undefined
  })
  const [adding, setAdding] = useState(false)
  // The MCP whose access is being configured, if any
  const [configuring, setConfiguring] = useState<Mcp>()
  const dialogOpen = adding || configuring !== undefined

  // A dialog starts without the last failure's message
  function openAdd() {
    setError(undefined)
    setAdding(true)
  }

  function openConfigureAccess(mcp: Mcp) {
    setError(undefined)
    setConfiguring(mcp)
  }

  // Drop ?authError= so a reload doesn't show it again
  useEffect(() => {
    if (searchParams.has('authError')) setSearchParams({}, { replace: true })
  }, [searchParams, setSearchParams])

  useEffect(() => {
    listMcps()
      .then(setMcps)
      .catch((reason: Error) => setError(`Couldn't load the MCPs: ${reason.message}`))
  }, [])

  // On failure the dialog stays open, so nothing typed is lost
  async function onAdd(mcp: NewMcp) {
    try {
      const added = await addMcp(mcp)
      setMcps((current) => [...(current ?? []), added])
      setAdding(false)
      setError(undefined)
    } catch (reason) {
      setError(`Couldn't add the MCP: ${(reason as Error).message}`)
    }
  }

  async function onSaveAccess(requiredRoles: string[]) {
    if (!configuring) return
    try {
      const updated = await setRequiredRoles(configuring.id, requiredRoles)
      setMcps((current) => current?.map((mcp) => (mcp.id === updated.id ? updated : mcp)))
      setConfiguring(undefined)
      setError(undefined)
    } catch (reason) {
      setError(`Couldn't save the roles: ${(reason as Error).message}`)
    }
  }

  return (
    <>
      <div className="page-head">
        <h1>MCPs</h1>
        <button type="button" className="btn btn-primary" onClick={openAdd}>
          <Plus aria-hidden />
          Add
        </button>
      </div>
      {/* While a dialog is open it shows the error itself: the page behind it is covered */}
      {error && !dialogOpen && <Callout type="error">{error}</Callout>}
      {adding && <AddMcpDialog onAdd={onAdd} onClose={() => setAdding(false)} error={error} />}
      {configuring && (
        <ConfigureAccessDialog
          mcp={configuring}
          roles={exampleRoles}
          onSave={onSaveAccess}
          onClose={() => setConfiguring(undefined)}
          error={error}
        />
      )}
      {!mcps ? (
        !error && (
          <div className="table-wrap" aria-busy="true" aria-label="Loading MCPs">
            <div className="skeleton" />
            <div className="skeleton" />
            <div className="skeleton" />
          </div>
        )
      ) : !mcps.length ? (
        <p className="hint">No MCPs yet. Add one to get started.</p>
      ) : (
        <McpTable
          mcps={mcps}
          onSignIn={(mcp) => window.location.assign(authorizeUrl(mcp.id))}
          onConfigureAccess={openConfigureAccess}
        />
      )}
    </>
  )
}

export default McpsPage
