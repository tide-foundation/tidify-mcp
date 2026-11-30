import { useId, type ReactNode } from 'react'
import styles from './Field.module.css'

// Spread onto the field's input, so the label, hint and error are tied to it
export type FieldControlProps = {
  id: string
  'aria-describedby'?: string
  'aria-invalid'?: true
}

type Props = {
  label: string
  hint?: string
  // Replaces the hint while set (guide 8.3)
  error?: string
  children: (control: FieldControlProps) => ReactNode
}

// A labelled form field: <Field label="Name">{(control) => <input {...control} />}</Field>
function Field({ label, hint, error, children }: Props) {
  const id = useId()
  const messageId = `${id}-message`
  const message = error ?? hint

  return (
    <div className={styles.field}>
      <label htmlFor={id}>{label}</label>
      {children({ id, 'aria-describedby': message ? messageId : undefined, 'aria-invalid': error ? true : undefined })}
      {message && (
        <p id={messageId} className={error ? 'error' : 'hint'}>
          {message}
        </p>
      )}
    </div>
  )
}

export default Field
