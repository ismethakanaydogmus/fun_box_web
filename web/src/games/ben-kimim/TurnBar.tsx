import { useEffect, useRef } from 'react'
import { Avatar } from '../../ui/Avatar'
import { useCountdown } from '../useCountdown'
import { HURRY_MS, TURN_MS, type BkView } from './types'

const clock = (ms: number) => {
  const s = Math.ceil(ms / 1000)
  return `${Math.floor(s / 60)}:${String(s % 60).padStart(2, '0')}`
}

/**
 * The strip at the very top, in its own space: whose turn, the clock ring and the hand.
 * Mine turns it green with one pulse.
 */
export function TurnBar({ view, meId }: { view: BkView; meId?: string }) {
  const left = useCountdown(view.remainingMs ?? 0, view)
  const seat = view.seats.find((s) => s.user.id === view.turnUser)
  const mine = !!meId && view.turnUser === meId
  const hurry = view.remainingMs !== null && left <= HURRY_MS
  const bar = useRef<HTMLDivElement>(null)

  useEffect(() => {
    if (!mine || window.matchMedia?.('(prefers-reduced-motion: reduce)').matches) return
    bar.current?.animate?.([{ transform: 'scale(1)' }, { transform: 'scale(1.04)' }, { transform: 'scale(1)' }], {
      duration: 420,
      easing: 'ease-out',
    })
  }, [mine, view.turn])

  const r = 15
  const full = 2 * Math.PI * r
  const share = view.remainingMs === null ? 1 : Math.min(1, left / TURN_MS)

  return (
    <div
      ref={bar}
      className={`sticky top-0 z-10 flex items-center gap-3 shrink-0 rounded-2xl border-2 border-ink px-3 py-1.5 shadow-[0_3px_0_var(--color-ink)] ${
        mine ? 'bg-felt text-card' : 'bg-card'
      }`}
    >
      {seat && <Avatar user={seat.user} size={36} />}
      <p aria-live="polite" className="min-w-0 flex-1 truncate font-display text-lg font-bold">
        {mine ? 'Sıra sende!' : seat ? `Sıra: ${seat.user.username}` : ''}
      </p>
      <span className={`text-sm font-semibold ${mine ? 'text-card/80' : 'text-ink-soft'}`}>{`El ${view.hand}/${view.settings.hands}`}</span>
      <span role="timer" aria-label="Kalan süre" className={`relative flex size-11 items-center justify-center ${hurry ? 'text-brick' : ''}`}>
        <svg viewBox="0 0 36 36" className="absolute inset-0 -rotate-90" aria-hidden>
          <circle cx="18" cy="18" r={r} fill="none" stroke="currentColor" strokeOpacity="0.2" strokeWidth="3" />
          <circle
            cx="18"
            cy="18"
            r={r}
            fill="none"
            stroke="currentColor"
            strokeWidth="3"
            strokeLinecap="round"
            strokeDasharray={full}
            strokeDashoffset={full * (1 - share)}
          />
        </svg>
        <span className="text-[0.7rem] font-bold tabular-nums">{view.remainingMs === null ? '' : clock(left)}</span>
      </span>
    </div>
  )
}
