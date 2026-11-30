import type { SubmitEvent } from 'react'
import type { DraftChange, McpDraft } from './draft.ts'

type Props = {
  draft: McpDraft
  onChange: DraftChange
  onCancel: () => void
  onContinue: () => void
}

function ServerStep({ draft, onChange, onCancel, onContinue }: Props) {
  function onSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    onContinue()
  }

  return (
    <form onSubmit={onSubmit}>
      <p>
        <label>
          Name
          <br />
          <input value={draft.name} onChange={(event) => onChange({ name: event.target.value })} required autoFocus />
        </label>
        <br />
        <small>Shown in the MCPs list.</small>
      </p>
      <p>
        <label>
          MCP server URL
          <br />
          <input
            type="url"
            value={draft.url}
            onChange={(event) => onChange({ url: event.target.value })}
            pattern="https://.*"
            placeholder="https://mcp.example.com/mcp"
            required
          />
        </label>
        <br />
        <small>The HTTPS address where the server accepts MCP requests.</small>
      </p>
      <button type="button" onClick={onCancel}>
        Cancel
      </button>{' '}
      <button type="submit" disabled={!draft.name.trim() || !draft.url.trim()}>
        Continue
      </button>
    </form>
  )
}

export default ServerStep
