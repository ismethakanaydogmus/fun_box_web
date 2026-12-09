import type { ReactNode } from 'react'
import { Button } from '../../ui/Button'

/** A segmented choice: big enough for a thumb, dark when picked, stays dark when read-only. */
export function Pick({
  pressed,
  disabled,
  onClick,
  children,
}: {
  pressed: boolean
  disabled?: boolean
  onClick: () => void
  children: ReactNode
}) {
  return (
    <Button
      aria-pressed={pressed}
      disabled={disabled}
      className={`min-h-12 px-3 ${pressed ? 'bg-ink! text-card! disabled:opacity-100' : ''}`}
      onClick={onClick}
    >
      {children}
    </Button>
  )
}
