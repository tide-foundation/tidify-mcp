import { Check, Copy } from 'lucide-react'
import { useState, type InputHTMLAttributes } from 'react'
import styles from './CopyInput.module.css'

// A read-only value with a copy button, for things to paste elsewhere (URLs, IDs)
function CopyInput({ value, ...input }: Omit<InputHTMLAttributes<HTMLInputElement>, 'readOnly'> & { value: string }) {
  const [copied, setCopied] = useState(false)
  const Icon = copied ? Check : Copy

  async function copy() {
    await navigator.clipboard.writeText(value)
    setCopied(true)
    setTimeout(() => setCopied(false), 2000)
  }

  return (
    <div className={styles.copy}>
      <input {...input} value={value} readOnly onFocus={(event) => event.target.select()} />
      <button type="button" className="btn btn-icon" onClick={copy} aria-label={copied ? 'Copied' : 'Copy'}>
        <Icon aria-hidden />
      </button>
    </div>
  )
}

export default CopyInput
