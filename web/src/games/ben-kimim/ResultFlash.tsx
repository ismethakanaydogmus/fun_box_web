import { useEffect, useRef, useState } from 'react'
import { avatarName } from './avatars'
import { lose, win } from './sound'
import { evidential } from './turkish'
import { RESULT_MS, type BkView } from './types'

type Said = { text: string; correct: boolean; seq: number }

/**
 * The end of a guess, said once in the middle: "Doğru! Mert, Zeynep'miş. +11" or "Yanlış! Mert elendi".
 * Opening the screen on an old result (a reload, a reconnect) says nothing.
 */
export function ResultFlash({ view, meId }: { view: BkView; meId?: string }) {
  const seen = useRef(view.lastResult?.seq ?? 0)
  const [said, setSaid] = useState<Said | null>(null)

  useEffect(() => {
    const r = view.lastResult
    if (!r || r.seq === seen.current) return
    seen.current = r.seq
    const who = view.seats.find((s) => s.user.id === r.user)?.user.username ?? ''
    const text = r.correct ? `Doğru! ${who}, ${evidential(avatarName(r.avatar))}. +${r.points}` : `Yanlış! ${who} elendi`
    // eslint-disable-next-line react/set-state-in-effect -- the flash answers a result from the server
    setSaid({ text, correct: r.correct, seq: r.seq })
    if (r.user === meId) (r.correct ? win : lose)()
  }, [view, meId])

  useEffect(() => {
    if (!said) return
    const hide = setTimeout(() => setSaid(null), RESULT_MS)
    return () => clearTimeout(hide)
  }, [said])

  return (
    <>
      <p role="status" className="sr-only">
        {said?.text ?? ''}
      </p>
      {said && (
        <div aria-hidden className="pointer-events-none fixed inset-0 z-40 grid place-items-center px-6">
          <div
            key={said.seq}
            className={`piece deal-in max-w-full px-6 py-4 text-center font-display text-3xl leading-tight font-black ${
              said.correct ? 'bg-felt! text-card' : 'bg-brick! text-card'
            }`}
          >
            {said.text}
          </div>
        </div>
      )}
    </>
  )
}
