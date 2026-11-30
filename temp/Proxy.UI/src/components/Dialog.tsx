import { X } from 'lucide-react'
import { useEffect, useId, useRef, useState, type ReactNode } from 'react'
import Callout from './Callout.tsx'
import styles from './Dialog.module.css'

type Props = {
  title: string
  // e.g. "Step 1 of 2", shown above the title
  step?: string
  // Shown under the title, e.g. when saving failed
  error?: string
  onClose: () => void
  children: ReactNode
}

// A native <dialog> opened with showModal(): a backdrop over the page, focus kept inside, Escape closes it (guide 8.9).
// Mount it to open it, unmount it to close it. Lay its content out with DialogBody and DialogFooter.
function Dialog({ title, step, error, onClose, children }: Props) {
  const dialog = useRef<HTMLDialogElement>(null)
  const titleId = useId()
  // Whatever opened the dialog gets focus back when it closes
  const [trigger] = useState(() => document.activeElement as HTMLElement | null)

  // No close() on cleanup: it would fire onClose, and StrictMode's double-run would then unmount the dialog at once.
  // Unmounting removes the element, which ends the overlay anyway. While the dialog is open the trigger is inert,
  // so StrictMode's extra cleanup can't move focus to it.
  useEffect(() => {
    if (!dialog.current?.open) dialog.current?.showModal()
    return () => trigger?.focus()
  }, [trigger])

  return (
    // onClose also fires when Escape closes the dialog
    <dialog ref={dialog} className={styles.dialog} onClose={onClose} aria-labelledby={titleId}>
      <button type="button" className={`btn btn-icon ${styles.close}`} onClick={onClose} aria-label="Close">
        <X aria-hidden />
      </button>
      {step && <p className={`hint ${styles.step}`}>{step}</p>}
      <h2 id={titleId} className={styles.title}>
        {title}
      </h2>
      {error && (
        <div className={styles.error}>
          <Callout type="error">{error}</Callout>
        </div>
      )}
      {children}
    </dialog>
  )
}

// The dialog's content, spaced 24px apart
export function DialogBody({ children }: { children: ReactNode }) {
  return <div className={styles.body}>{children}</div>
}

// Secondary action on the left (start), primary actions on the right (children)
export function DialogFooter({ start, children }: { start?: ReactNode; children: ReactNode }) {
  return (
    <div className={styles.footer}>
      {start}
      <div className={styles.end}>{children}</div>
    </div>
  )
}

export default Dialog
