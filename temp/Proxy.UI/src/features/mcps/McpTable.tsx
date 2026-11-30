import { Check } from 'lucide-react'
import type { Mcp } from './mcp.ts'
import styles from './McpTable.module.css'

type Props = {
  mcps: Mcp[]
  onSignIn: (mcp: Mcp) => void
  onConfigureAccess: (mcp: Mcp) => void
}

function McpTable({ mcps, onSignIn, onConfigureAccess }: Props) {
  return (
    <div className="table-wrap">
      <table>
        <thead>
          <tr>
            <th scope="col">Name</th>
            <th scope="col">Type</th>
            <th scope="col">URL</th>
            <th scope="col">Authenticated</th>
            <th scope="col" className={styles.action}>
              Configure access
            </th>
          </tr>
        </thead>
        <tbody>
          {mcps.map((mcp) => (
            <tr key={mcp.id}>
              <td className={styles.name}>{mcp.name}</td>
              <td>{mcp.type}</td>
              <td className={styles.url} title={mcp.url}>
                {mcp.url}
              </td>
              <td>
                <AuthenticationStatus mcp={mcp} onSignIn={() => onSignIn(mcp)} />
              </td>
              <td className={styles.action}>
                <button type="button" className="btn btn-secondary" onClick={() => onConfigureAccess(mcp)}>
                  Configure access
                </button>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}

// A word for every state, plus the action when one is needed (guide 8.7)
function AuthenticationStatus({ mcp, onSignIn }: { mcp: Mcp; onSignIn: () => void }) {
  if (mcp.authentication === 'none') return <span className="hint">Not required</span>
  if (mcp.authenticated)
    return (
      <span className="status">
        <Check aria-hidden />
        Authenticated
      </span>
    )
  return (
    <span className={styles.needsSignIn}>
      <span className="pill">Needs sign-in</span>
      <button type="button" className="btn btn-secondary" onClick={onSignIn}>
        Sign in
      </button>
    </span>
  )
}

export default McpTable
