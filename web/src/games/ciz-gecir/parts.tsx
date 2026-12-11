import type { ReactNode } from 'react'
import { Button } from '../../ui/Button'

/** A choice among a few: pressed when chosen. */
export function Pick({ pressed, disabled, onClick, children }: { pressed: boolean; disabled?: boolean; onClick: () => void; children: ReactNode }) {
  return (
    <Button aria-pressed={pressed} disabled={disabled} onClick={onClick} className={`min-h-12 w-full px-3 ${pressed ? 'bg-ink! text-card! disabled:opacity-100' : ''}`}>
      {children}
    </Button>
  )
}
