import { useState } from 'react'
import type { NewMcp } from '../mcp.ts'
import Dialog from '../../../components/Dialog.tsx'
import AuthenticationStep from './AuthenticationStep.tsx'
import { emptyDraft, toNewMcp, type DraftChange, type McpDraft } from './draft.ts'
import ServerStep from './ServerStep.tsx'

type Props = {
  onAdd: (mcp: NewMcp) => void
  onClose: () => void
  error?: string
}

// Mount it to open it, unmount it to close it: every open starts from an empty draft.
function AddMcpDialog({ onAdd, onClose, error }: Props) {
  const [step, setStep] = useState<'server' | 'authentication'>('server')
  const [draft, setDraft] = useState<McpDraft>(emptyDraft)
  const change: DraftChange = (patch) => setDraft((current) => ({ ...current, ...patch }))

  return (
    <Dialog title="Add MCP" step={step === 'server' ? 'Step 1 of 2' : 'Step 2 of 2'} error={error} onClose={onClose}>
      {step === 'server' ? (
        <ServerStep draft={draft} onChange={change} onCancel={onClose} onContinue={() => setStep('authentication')} />
      ) : (
        <AuthenticationStep
          draft={draft}
          onChange={change}
          onBack={() => setStep('server')}
          onAdd={() => onAdd(toNewMcp(draft))}
        />
      )}
    </Dialog>
  )
}

export default AddMcpDialog
