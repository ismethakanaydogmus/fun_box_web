import { useEffect, useRef } from 'react'
import { avatarName } from './avatars'
import { Portrait } from './Portrait'
import { tension } from './sound'
import { SUSPENSE_MS, type BkView } from './types'

/** Small random jolts for three seconds; reduced motion gets a calm pulse instead. */
function shake(): Keyframe[] {
  const r = (n: number) => (Math.random() * 2 - 1) * n
  const frames: Keyframe[] = [{ transform: 'translate(0, 0) rotate(0deg)' }]
  for (let i = 1; i < 36; i++) {
    const k = 0.4 + (0.6 * i) / 36 // stronger towards the end
    frames.push({ transform: `translate(${r(5 * k).toFixed(1)}px, ${r(3 * k).toFixed(1)}px) rotate(${r(3 * k).toFixed(1)}deg)` })
  }
  frames.push({ transform: 'translate(0, 0) rotate(0deg)' })
  return frames
}

/** The moment of a guess, the same for everyone: who guesses whom, the card shaking, the phone buzzing. */
export function Suspense({ view, meId }: { view: BkView; meId?: string }) {
  const guess = view.guess
  const card = useRef<HTMLDivElement>(null)
  const key = guess ? `${view.hand}-${view.turn}-${guess.user}` : null
  const mine = !!guess && guess.user === meId

  useEffect(() => {
    if (!key) return
    navigator.vibrate?.([80, 120, 80, 120, 80, 120, 80])
    if (mine) tension(SUSPENSE_MS)
    const still = window.matchMedia?.('(prefers-reduced-motion: reduce)').matches
    card.current?.animate?.(
      still ? [{ transform: 'scale(1)' }, { transform: 'scale(1.06)' }, { transform: 'scale(1)' }] : shake(),
      // Until the result comes: the server's clock may reveal it a moment after the three seconds.
      still ? { duration: 1000, iterations: Infinity, easing: 'ease-in-out' } : { duration: SUSPENSE_MS, iterations: Infinity, easing: 'linear' },
    )
  }, [key, mine])

  if (!guess) return null
  const who = view.seats.find((s) => s.user.id === guess.user)?.user.username ?? ''
  const text = mine ? `Tahmin ediyorsun: ${avatarName(guess.avatar)}…` : `${who} tahmin ediyor: ${avatarName(guess.avatar)}…`

  return (
    <div role="alertdialog" aria-label="Tahmin" className="fixed inset-0 z-40 grid place-items-center bg-ink/55 px-6">
      <div
        ref={card}
        data-card
        className="flex max-w-xs flex-col items-center gap-3 rounded-2xl border-2 border-ink bg-card p-4 shadow-[0_6px_0_var(--color-ink)]"
      >
        <p role="status" className="text-center font-display text-2xl leading-tight font-black text-balance">
          {text}
        </p>
        <Portrait id={guess.avatar} size={160} />
      </div>
    </div>
  )
}
