import type { SubmitEvent } from 'react'
import Callout from '../../../components/Callout.tsx'
import { DialogBody, DialogFooter } from '../../../components/Dialog.tsx'
import type { McpAuthentication } from '../mcp.ts'
import styles from './AuthenticationStep.module.css'
import type { DraftChange, McpDraft } from './draft.ts'
import OAuthClientFields from './OAuthClientFields.tsx'
import RequestHeaders from './RequestHeaders.tsx'

const options: { value: McpAuthentication; label: string; description: string }[] = [
  {
    value: 'oauth',
    label: 'Sign in now',
    description: "Sign in through the server's OAuth flow. Everyone using this MCP through Proxy shares that sign-in.",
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
      <DialogBody>
        <div>
          <p className={styles.name}>{draft.name}</p>
          <p className={styles.url}>{draft.url}</p>
        </div>

        <fieldset>
          <legend>Authentication</legend>
          {options.map((option) => (
            <label key={option.value} className="option">
              <input
                type="radio"
                name="authentication"
                checked={draft.authentication === option.value}
                onChange={() => onChange({ authentication: option.value })}
              />
              <span className="option-title">{option.label}</span>
              <span className="hint">{option.description}</span>
            </label>
          ))}
        </fieldset>

        {draft.authentication === 'oauth' && <OAuthClientFields draft={draft} onChange={onChange} />}

        {draft.authentication === 'none' && (
          <Callout type="warning">
            Without sign-in, anyone with the server URL can use this MCP. If the server uses an API key instead of OAuth,
            add it under Request headers below.
          </Callout>
        )}

        <RequestHeaders headers={draft.headers} onChange={(headers) => onChange({ headers })} />
      </DialogBody>
      <DialogFooter
        start={
          <button type="button" className="btn btn-secondary" onClick={onBack}>
            Back
          </button>
        }
      >
        <button type="submit" className="btn btn-primary">
          Add
        </button>
      </DialogFooter>
    </form>
  )
}

export default AuthenticationStep
