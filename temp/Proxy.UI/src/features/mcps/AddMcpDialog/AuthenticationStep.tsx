import type { SubmitEvent } from 'react'
import type { McpAuthentication } from '../mcp.ts'
import type { DraftChange, McpDraft } from './draft.ts'
import RequestHeaders from './RequestHeaders.tsx'

const options: { value: McpAuthentication; label: string; description: string }[] = [
  {
    value: 'sign-in',
    label: 'Sign in now',
    description: "Each user signs in through the server's OAuth flow before they can use any tools or resources.",
  },
  {
    value: 'none',
    label: 'No sign-in',
    description: 'For servers with open access, or servers that use an API key instead of OAuth.',
  },
]

type Props = {
  draft: McpDraft
  onChange: DraftChange
  onBack: () => void
  onAdd: () => void
}

function AuthenticationStep({ draft, onChange, onBack, onAdd }: Props) {
  function onSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    onAdd()
  }

  return (
    <form onSubmit={onSubmit}>
      <p>
        <strong>{draft.name}</strong>
        <br />
        <code>{draft.url}</code>
      </p>

      <fieldset>
        <legend>Authentication</legend>
        {options.map((option) => (
          <div key={option.value}>
            <label>
              <input
                type="radio"
                name="authentication"
                checked={draft.authentication === option.value}
                onChange={() => onChange({ authentication: option.value })}
              />
              {option.label}
            </label>
            <br />
            <small>{option.description}</small>
          </div>
        ))}
      </fieldset>

      {draft.authentication === 'none' && (
        <p role="note">
          ⚠ Without sign-in, anyone with the server URL can use this MCP. If the server uses an API key instead of OAuth,
          add it under Request headers below.
        </p>
      )}

      <RequestHeaders headers={draft.headers} onChange={(headers) => onChange({ headers })} />

      <p>
        <button type="button" onClick={onBack}>
          Back
        </button>{' '}
        <button type="submit">Add</button>
      </p>
    </form>
  )
}

export default AuthenticationStep
