import { useEffect, useId, useRef, type ReactNode } from 'react'

type Props = {
  title: string
  // Shown at the top of the dialog, e.g. when saving failed
  error?: string
  onClose: () => void
  children: ReactNode
}

// A native <dialog> opened with showModal(): a backdrop over the page, focus kept inside, Escape closes it.
// Mount it to open it, unmount it to close it.
function Dialog({ title, error, onClose, children }: Props) {
  const dialog = useRef<HTMLDialogElement>(null)
  const titleId = useId()

  // No close() on cleanup: it would fire onClose, and StrictMode's double-run would then unmount the dialog at once.
  // Unmounting removes the element, which ends the overlay anyway.
  useEffect(() => {
    if (!dialog.current?.open) dialog.current?.showModal()
  }, [])

  return (
    // onClose also fires when Escape closes the dialog
    <dialog ref={dialog} onClose={onClose} aria-labelledby={titleId}>
      <h2 id={titleId}>{title}</h2>
      <button type="button" onClick={onClose} aria-label="Close">
        ×
      </button>
      {error && <p role="alert">{error}</p>}
      {children}
    </dialog>
  )
}

export default Dialog
