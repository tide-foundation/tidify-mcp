import { CircleAlert, Info, TriangleAlert } from 'lucide-react'
import type { ReactNode } from 'react'
import styles from './Callout.module.css'

const icons = { info: Info, warning: TriangleAlert, error: CircleAlert }

type Props = {
  type: keyof typeof icons
  children: ReactNode
}

// For something the user must understand before they continue (guide 8.5). An error is announced as it appears.
function Callout({ type, children }: Props) {
  const Icon = icons[type]
  return (
    <div className={`${styles.callout} ${styles[type]}`} role={type === 'error' ? 'alert' : 'note'}>
      <Icon className={styles.icon} aria-hidden />
      <div>{children}</div>
    </div>
  )
}

export default Callout
