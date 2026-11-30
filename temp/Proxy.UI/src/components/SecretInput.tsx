import { Eye, EyeOff } from 'lucide-react'
import { useState, type InputHTMLAttributes } from 'react'
import styles from './SecretInput.module.css'

// A password field with a show/hide toggle, for API keys, tokens and secrets (guide 8.3)
function SecretInput(input: Omit<InputHTMLAttributes<HTMLInputElement>, 'type'>) {
  const [visible, setVisible] = useState(false)
  const Icon = visible ? EyeOff : Eye

  return (
    <div className={styles.secret}>
      <input {...input} type={visible ? 'text' : 'password'} autoComplete="off" />
      <button
        type="button"
        className="btn btn-icon"
        onClick={() => setVisible(!visible)}
        aria-label={visible ? 'Hide value' : 'Show value'}
        aria-pressed={visible}
        disabled={input.disabled}
      >
        <Icon aria-hidden />
      </button>
    </div>
  )
}

export default SecretInput
