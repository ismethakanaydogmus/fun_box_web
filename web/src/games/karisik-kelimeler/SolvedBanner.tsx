import { useEffect, useRef, useState } from 'react'
import type { KarisikPlayerView, KarisikStage, Solved } from './types'

const SHOW_MS = 2000
const FADE_MS = 400

/**
 * "ayse doğru bildi! +5", big in the middle of the screen, the moment a round is solved: it grows in, stays and
 * fades away. Opening a round that was already solved (a reload, a reconnect) shows nothing.
 */
export function SolvedBanner({ stage, solved, players }: { stage: KarisikStage; solved: Solved | null; players: KarisikPlayerView[] }) {
  const prev = useRef(stage)
  const [shown, setShown] = useState<Solved | null>(null)
  const box = useRef<HTMLDivElement>(null)

  useEffect(() => {
    const was = prev.current
    prev.current = stage
    if (was === stage) return
    // eslint-disable-next-line react/set-state-in-effect -- the banner answers a change of stage from the server
    setShown(was === 'playing' && stage === 'roundOver' && solved ? solved : null)
    if (was === 'playing' && stage === 'roundOver' && solved) navigator.vibrate?.(60)
  }, [stage, solved])

  useEffect(() => {
    if (!shown) return
    const el = box.current
    const still = window.matchMedia?.('(prefers-reduced-motion: reduce)').matches
    el?.animate?.(
      still
        ? [{ opacity: 0 }, { opacity: 1 }]
        : [
            { opacity: 0, transform: 'scale(0.8)' },
            { opacity: 1, transform: 'scale(1)' },
          ],
      { duration: 280, easing: 'cubic-bezier(0.2, 0.9, 0.3, 1.25)' },
    )
    const fade = setTimeout(() => el?.animate?.([{ opacity: 1 }, { opacity: 0 }], { duration: FADE_MS, fill: 'forwards' }), SHOW_MS - FADE_MS)
    const hide = setTimeout(() => setShown(null), SHOW_MS)
    return () => {
      clearTimeout(fade)
      clearTimeout(hide)
    }
  }, [shown])

  const name = shown ? (players.find((p) => p.user.id === shown.user)?.user.username ?? '') : ''
  return (
    <>
      {/* Always mounted, so a screen reader announces the text when it is filled in. */}
      <p role="status" className="sr-only">
        {shown ? `${name} doğru bildi! +${shown.points}` : ''}
      </p>
      {shown && (
        <div aria-hidden data-testid="solved-banner" className="pointer-events-none fixed inset-0 z-40 grid place-items-center px-6">
          <div ref={box} className="piece flex max-w-full flex-col items-center gap-1 bg-felt! px-6 py-5 text-center text-card">
            <span className="max-w-full truncate font-display text-3xl leading-tight font-black">{name}</span>{' '}
            <span className="font-display text-2xl font-bold">
              doğru bildi! <span className="text-mustard">+{shown.points}</span>
            </span>
          </div>
        </div>
      )}
    </>
  )
}
