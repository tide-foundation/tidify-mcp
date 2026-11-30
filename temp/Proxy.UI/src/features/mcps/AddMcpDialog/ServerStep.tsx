import { useState, type SubmitEvent } from 'react'
import { DialogBody, DialogFooter } from '../../../components/Dialog.tsx'
import Field from '../../../components/Field.tsx'
import { isHttpsUrl, type DraftChange, type McpDraft } from './draft.ts'

type Props = {
  draft: McpDraft
  onChange: DraftChange
  onCancel: () => void
  onContinue: () => void
}

function ServerStep({ draft, onChange, onCancel, onContinue }: Props) {
  // Errors show once a field has been left, not while typing (guide 8.3)
  const [left, setLeft] = useState({ name: false, url: false })
  const nameError = draft.name.trim() ? undefined : 'Enter a name.'
  const urlError = isHttpsUrl(draft.url.trim()) ? undefined : 'Enter an https:// address, such as https://mcp.example.com/mcp.'

  function onSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    onContinue()
  }

  return (
    <form onSubmit={onSubmit} noValidate>
      <DialogBody>
        <Field label="Name" hint="Shown in the MCPs list." error={left.name ? nameError : undefined}>
          {(control) => (
            <input
              {...control}
              value={draft.name}
              onChange={(event) => onChange({ name: event.target.value })}
              onBlur={() => setLeft({ ...left, name: true })}
              autoComplete="off"
              autoFocus
            />
          )}
        </Field>
        <Field
          label="MCP server URL"
          hint="The HTTPS address where the server accepts MCP requests."
          error={left.url ? urlError : undefined}
        >
          {(control) => (
            <input
              {...control}
              type="url"
              className="mono"
              value={draft.url}
              onChange={(event) => onChange({ url: event.target.value })}
              onBlur={() => setLeft({ ...left, url: true })}
              placeholder="https://mcp.example.com/mcp"
              autoComplete="off"
            />
          )}
        </Field>
      </DialogBody>
      <DialogFooter
        start={
          <button type="button" className="btn btn-secondary" onClick={onCancel}>
            Cancel
          </button>
        }
      >
        <button type="submit" className="btn btn-primary" disabled={Boolean(nameError || urlError)}>
          Continue
        </button>
      </DialogFooter>
    </form>
  )
}

export default ServerStep
