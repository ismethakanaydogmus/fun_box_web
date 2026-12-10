import { useEffect, useRef, useState } from 'react'
import type { SonKartView } from './types'

const SHOW_MS = 1800
const FADE_MS = 350

type Said = { text: string; tone: 'call' | 'catch' | 'out'; key: number }
const TONES = { call: 'bg-mustard! text-ink', catch: 'bg-brick! text-card', out: 'bg-felt! text-card' }

/**
 * The big moments, said once in the middle of the screen: "ayse: Son kart!", "ali yakalandı! +2", "ayse elini
 * bitirdi!". Opening the screen on one of them (a reload, a reconnect) says nothing.
 */
export function Shout({ view }: { view: SonKartView }) {
  const prev = useRef({ seq: view.lastMove?.seq ?? 0, stage: view.stage })
  const [said, setSaid] = useState<Said | null>(null)
  const box = useRef<HTMLDivElement>(null)

  useEffect(() => {
    const was = prev.current
    const move = view.lastMove
    prev.current = { seq: move?.seq ?? 0, stage: view.stage }
    const name = (id: string) => view.seats.find((s) => s.user.id === id)?.user.username ?? ''
    let next: Omit<Said, 'key'> | null = null
    if (was.stage === 'playing' && view.stage !== 'playing' && view.result)
      next = { text: `${name(view.result.winner)} elini bitirdi!`, tone: 'out' }
    else if (move && move.seq !== was.seq && move.kind === 'call') next = { text: `${name(move.user)}: Son kart!`, tone: 'call' }
    else if (move && move.seq !== was.seq && move.kind === 'catch')
      next = { text: `${name(move.user)} yakalandı! +${move.count}`, tone: 'catch' }
    if (!next) return
    // eslint-disable-next-line react/set-state-in-effect -- the shout answers a move from the server
    setSaid({ ...next, key: move?.seq ?? 0 })
    navigator.vibrate?.(next.tone === 'call' ? 30 : 60)
  }, [view])

  useEffect(() => {
    if (!said) return
    const el = box.current
    const still = window.matchMedia?.('(prefers-reduced-motion: reduce)').matches
    el?.animate?.(
      still
        ? [{ opacity: 0 }, { opacity: 1 }]
        : [
            { opacity: 0, transform: 'scale(0.7) rotate(-4deg)' },
            { opacity: 1, transform: 'scale(1) rotate(-2deg)' },
          ],
      { duration: 260, easing: 'cubic-bezier(0.2, 0.9, 0.3, 1.3)', fill: 'forwards' },
    )
    const fade = setTimeout(() => el?.animate?.([{ opacity: 1 }, { opacity: 0 }], { duration: FADE_MS, fill: 'forwards' }), SHOW_MS - FADE_MS)
    const hide = setTimeout(() => setSaid(null), SHOW_MS)
    return () => {
      clearTimeout(fade)
      clearTimeout(hide)
    }
  }, [said])

  return (
    <>
      <p role="status" className="sr-only">
        {said?.text ?? ''}
      </p>
      {said && (
        <div aria-hidden className="pointer-events-none fixed inset-0 z-40 grid place-items-center px-6">
          <div
            ref={box}
            key={said.key}
            className={`piece max-w-full px-6 py-4 text-center font-display text-3xl leading-tight font-black ${TONES[said.tone]}`}
          >
            {said.text}
          </div>
        </div>
      )}
    </>
  )
}
