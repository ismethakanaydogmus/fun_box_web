import type { ReactNode } from 'react'
import { Avatar } from '../../ui/Avatar'
import { Button } from '../../ui/Button'
import { CardFace } from './CardFace'
import type { HandResult, SeatView } from './types'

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

/** Everyone by total points; equal totals share a place (1, 2, 2, 4). */
export function Standings({ seats, winners = [] }: { seats: SeatView[]; winners?: string[] }) {
  const sorted = [...seats].sort((a, b) => b.total - a.total)
  return (
    <ol aria-label="Sıralama" className="piece flex flex-col divide-y-2 divide-ink/10 p-1">
      {sorted.map((s) => {
        const place = sorted.findIndex((o) => o.total === s.total) + 1
        const won = winners.includes(s.user.id)
        return (
          <li
            key={s.user.id}
            aria-label={`${place}. ${s.user.username}, ${s.total} puan`}
            className={`flex items-center gap-3 px-3 py-2 ${won ? 'rounded-lg bg-mustard/30' : ''}`}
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

/** The cards left in each loser's hand, turned over, with what they were worth. */
export function Revealed({ result, seats }: { result: HandResult; seats: SeatView[] }) {
  const name = (id: string) => seats.find((s) => s.user.id === id)?.user.username ?? ''
  // Someone who has left meanwhile has no seat, and so no name to show.
  const rows = result.hands.filter((h) => h.user !== result.winner && seats.some((s) => s.user.id === h.user))
  return (
    <ul aria-label="Kalan kartlar" className="flex flex-col gap-3">
      {rows.map((h) => (
        <li key={h.user} aria-label={`${name(h.user)}: ${h.cards.length} kart, ${h.points} puan`} className="flex flex-col gap-1">
          <p aria-hidden className="flex justify-between text-sm">
            <span className="font-semibold">{name(h.user)}</span>
            <span className="text-ink-soft tabular-nums">{h.points} puan</span>
          </p>
          <div className="flex flex-wrap gap-1">
            {h.cards.map((c) => (
              <CardFace key={c.id} card={c} size="sm" />
            ))}
          </div>
        </li>
      ))}
    </ul>
  )
}
