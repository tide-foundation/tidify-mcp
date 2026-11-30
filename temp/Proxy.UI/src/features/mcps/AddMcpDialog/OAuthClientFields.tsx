import Field from '../../../components/Field.tsx'
import SecretInput from '../../../components/SecretInput.tsx'
import type { DraftChange, McpDraft } from './draft.ts'
import styles from './OAuthClientFields.module.css'

type Props = {
  draft: McpDraft
  onChange: DraftChange
}

// A pre-registered OAuth client, collapsed under "Advanced"
function OAuthClientFields({ draft, onChange }: Props) {
  return (
    <details className={styles.advanced}>
      <summary>Advanced</summary>
      <p className="hint">
        Only needed if the authorization server requires a pre-registered client. Leave empty to identify Proxy by its
        client metadata document.
      </p>
      <Field label="OAuth client ID (optional)">
        {(control) => (
          <input
            {...control}
            className="mono"
            value={draft.oauthClientId}
            onChange={(event) => onChange({ oauthClientId: event.target.value })}
            autoComplete="off"
          />
        )}
      </Field>
      <Field label="OAuth client secret (optional)" hint="Needs a client ID.">
        {(control) => (
          <SecretInput
            {...control}
            className="mono"
            value={draft.oauthClientSecret}
            onChange={(event) => onChange({ oauthClientSecret: event.target.value })}
            disabled={!draft.oauthClientId.trim()}
          />
        )}
      </Field>
    </details>
  )
}

export default OAuthClientFields
