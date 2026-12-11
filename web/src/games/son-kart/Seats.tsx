import { useEffect, useRef } from 'react'
import { Avatar } from '../../ui/Avatar'
import { HURRY_MS, TURN_MS, type SeatView } from './types'

const RING = 2 * Math.PI * 25

/** Everyone at the table in turn order, in a strip that slides sideways and keeps the player on turn in view. */
export function Seats({
  seats,
  turnUser,
  direction,
  remainingMs,
  meId,
}: {
  seats: SeatView[]
  turnUser: string | null
  direction: 1 | -1
  remainingMs: number
  meId?: string
}) {
  const strip = useRef<HTMLUListElement>(null)
  useEffect(() => {
    const box = strip.current
    const seat = box?.querySelector<HTMLElement>(`[data-user="${turnUser}"]`)
    if (!box || !seat) return
    const smooth = !window.matchMedia?.('(prefers-reduced-motion: reduce)').matches
    box.scrollTo?.({ left: seat.offsetLeft - (box.clientWidth - seat.offsetWidth) / 2, behavior: smooth ? 'smooth' : 'auto' })
  }, [turnUser])
  const hurry = remainingMs <= HURRY_MS

  return (
    <div className="flex shrink-0 flex-col gap-1">
      <p className="flex items-center gap-2 text-xs text-ink-soft">
        <span aria-hidden className={`h-px flex-1 bg-ink-soft/40 ${direction === 1 ? '' : 'order-2'}`} />
        <span>{direction === 1 ? 'Sıra sağa doğru →' : '← Sıra sola doğru'}</span>
      </p>
      <ul ref={strip} aria-label="Masadakiler" className="flex gap-1 overflow-x-auto px-1 pt-1 pb-1 [scrollbar-width:none]">
        {seats.map((s) => {
          const on = s.user.id === turnUser
          return (
            <li
              key={s.user.id}
              data-user={s.user.id}
              aria-label={`${s.user.username}, ${s.lastCard ? 'son kart' : `${s.cards} kart`}${s.connected ? '' : ', bağlantı yok'}`}
              aria-current={on ? 'true' : undefined}
              className="flex w-16 shrink-0 flex-col items-center gap-0.5"
            >
              <span className="relative grid size-14 place-items-center">
                {on && (
                  <svg aria-hidden viewBox="0 0 56 56" className="absolute inset-0 -rotate-90">
                    <circle cx="28" cy="28" r="25" fill="none" stroke="currentColor" strokeOpacity=".15" strokeWidth="4" />
                    <circle
                      cx="28"
                      cy="28"
                      r="25"
                      fill="none"
                      strokeWidth="4"
                      strokeLinecap="round"
                      className={`transition-[stroke-dashoffset] duration-300 ease-linear ${hurry ? 'stroke-brick' : 'stroke-felt'}`}
                      strokeDasharray={RING}
                      strokeDashoffset={RING * (1 - Math.max(0, Math.min(1, remainingMs / TURN_MS)))}
                    />
                  </svg>
                )}
                <Avatar user={s.user} size={42} dim={!s.connected} />
                <span aria-hidden className="absolute -right-2 -bottom-0.5 flex items-end gap-0.5">
                  {/* A small fan of cards, up to three, next to the count. */}
                  <span className="flex pb-0.5">
                    {[0, 1, 2].slice(0, Math.min(s.cards, 3)).map((i, _, all) => (
                      <span
                        key={i}
                        className="-ml-1.5 h-4 w-3 rounded-[3px] border-[1.5px] border-ink bg-card first:ml-0"
                        style={{ transform: `rotate(${(i - (all.length - 1) / 2) * 16}deg)` }}
                      />
                    ))}
                  </span>
                  <span
                    className={`relative min-w-6 rounded-full border-2 border-ink px-1 text-center text-xs font-bold tabular-nums ${s.lastCard ? 'bg-brick text-card' : 'bg-card'}`}
                  >
                    {s.cards}
                  </span>
                </span>
              </span>
              <span aria-hidden className={`w-full truncate text-center text-xs ${s.user.id === meId ? 'font-bold' : ''}`}>
                {s.user.id === meId ? 'sen' : s.user.username}
              </span>
              {s.lastCard && (
                <span aria-hidden className="rounded-full bg-brick px-1.5 text-[0.65rem] leading-4 font-semibold text-card">
                  Son kart
                </span>
              )}
            </li>
          )
        })}
      </ul>
    </div>
  )
}
