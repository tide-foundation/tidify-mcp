import { Plus } from 'lucide-react'
import SecretInput from '../../../components/SecretInput.tsx'
import { maxHeaders, newHeaderRow, type HeaderRow } from './draft.ts'
import styles from './RequestHeaders.module.css'

type Props = {
  headers: HeaderRow[]
  onChange: (headers: HeaderRow[]) => void
}

function RequestHeaders({ headers, onChange }: Props) {
  function update(id: string, change: Partial<HeaderRow>) {
    onChange(headers.map((header) => (header.id === id ? { ...header, ...change } : header)))
  }

  return (
    <fieldset>
      <legend>Request headers</legend>
      <p className="hint">Sent with every request to this MCP, such as an API key. You can add up to {maxHeaders}.</p>
      {headers.length > 0 && (
        <div className={styles.rows}>
          {headers.map((header, index) => (
            <div key={header.id} className={styles.row}>
              <input
                className="mono"
                value={header.name}
                onChange={(event) => update(header.id, { name: event.target.value })}
                placeholder="Header name"
                aria-label={`Header ${index + 1} name`}
                required
              />
              <SecretInput
                className="mono"
                value={header.value}
                onChange={(event) => update(header.id, { value: event.target.value })}
                placeholder="Value"
                aria-label={`Header ${index + 1} value`}
                required
              />
              <button
                type="button"
                className="btn btn-danger"
                onClick={() => onChange(headers.filter((other) => other.id !== header.id))}
              >
                Remove
              </button>
            </div>
          ))}
        </div>
      )}
      <button
        type="button"
        className={`btn btn-secondary ${styles.add}`}
        onClick={() => onChange([...headers, newHeaderRow()])}
        disabled={headers.length >= maxHeaders}
      >
        <Plus aria-hidden />
        Add header
      </button>
    </fieldset>
  )
}

export default RequestHeaders
