import { maxHeaders, newHeaderRow, type HeaderRow } from './draft.ts'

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
      <small>Sent with every request to this MCP, such as an API key. You can add up to {maxHeaders}.</small>
      {headers.map((header, index) => (
        <div key={header.id}>
          <input
            value={header.name}
            onChange={(event) => update(header.id, { name: event.target.value })}
            placeholder="Header name"
            aria-label={`Header ${index + 1} name`}
            required
          />{' '}
          <input
            type="password"
            value={header.value}
            onChange={(event) => update(header.id, { value: event.target.value })}
            placeholder="Value"
            aria-label={`Header ${index + 1} value`}
            autoComplete="off"
            required
          />{' '}
          <button type="button" onClick={() => onChange(headers.filter((other) => other.id !== header.id))}>
            Remove
          </button>
        </div>
      ))}
      {headers.length < maxHeaders && (
        <div>
          <button type="button" onClick={() => onChange([...headers, newHeaderRow()])}>
            + Add header
          </button>
        </div>
      )}
    </fieldset>
  )
}

export default RequestHeaders
