import type { ReactNode } from 'react'
import { Avatar } from '../../ui/Avatar'
import { Button } from '../../ui/Button'
import type { BkSeat } from './types'

/** A pressable choice chip; dark when chosen. */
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

/** Everyone by total points; equal totals share a place (1, 1, 3). */
export function Standings({ seats, winners = [] }: { seats: BkSeat[]; winners?: string[] }) {
  const sorted = [...seats].sort((a, b) => b.total - a.total)
  return (
    <ol aria-label="Sıralama" className="piece flex flex-col divide-y-2 divide-ink/10 p-1">
      {sorted.map((s) => {
        const place = sorted.findIndex((o) => o.total === s.total) + 1
        return (
          <li
            key={s.user.id}
            aria-label={`${place}. ${s.user.username}, ${s.total} puan`}
            className={`flex items-center gap-3 px-3 py-2 ${winners.includes(s.user.id) ? 'rounded-lg bg-mustard/30' : ''}`}
          >
            <span aria-hidden className="w-6 text-center font-display text-lg font-black tabular-nums">
              {place}
            </span>
            <Avatar user={s.user} size={32} dim={!s.connected} />
            <span aria-hidden className="min-w-0 flex-1 truncate font-semibold">
              {s.user.username}
            </span>
            <span aria-hidden className="font-bold tabular-nums">
              {s.total}
            </span>
          </li>
        )
      })}
    </ol>
  )
}
