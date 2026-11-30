import { useEffect, useState } from 'react'
import AddMcpDialog from './AddMcpDialog/AddMcpDialog.tsx'
import { addMcp, listMcps, setRequiredRoles } from '../../api/mcps.ts'
import ConfigureAccessDialog from './ConfigureAccessDialog.tsx'
import type { Mcp, NewMcp } from './mcp.ts'

// Placeholder roles until they come from Proxy.Server
const exampleRoles = ['admin', 'developer', 'support', 'viewer']

function McpsPage() {
  // Undefined until the first load finishes
  const [mcps, setMcps] = useState<Mcp[]>()
  const [error, setError] = useState<string>()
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
      <h1>MCPs</h1>
      <button onClick={openAdd}>+ Add</button>
      {/* While a dialog is open it shows the error itself: the page behind it is covered */}
      {error && !dialogOpen && <p role="alert">{error}</p>}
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
        !error && <p>Loading...</p>
      ) : !mcps.length ? (
        <p>No MCPs yet.</p>
      ) : (
        <table>
          <thead>
            <tr>
              <th>Name</th>
              <th>Type</th>
              <th>URL</th>
              <th>Authenticated</th>
              <th>Configure Access</th>
            </tr>
          </thead>
          <tbody>
            {mcps.map((mcp) => (
              <tr key={mcp.id}>
                <td>{mcp.name}</td>
                <td>{mcp.type}</td>
                <td>{mcp.url}</td>
                <td>
                  {mcp.authenticated ? (
                    <span aria-label="Authenticated">✓</span>
                  ) : (
                    <button>Needs Auth</button>
                  )}
                </td>
                <td>
                  <button onClick={() => openConfigureAccess(mcp)}>Configure Access</button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </>
  )
}

export default McpsPage
