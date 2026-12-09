import { useCallback, useEffect, useRef, useState, type KeyboardEvent } from 'react'
import { useAuth } from '../../lib/auth'
import { useRealtime } from '../../lib/realtime'
import { Button } from '../../ui/Button'
import { useCountdown } from '../useCountdown'
import { useGameAction } from '../useGameAction'
import { useWakeLock } from '../useWakeLock'
import { labelOf, MAX_ANSWER, startsWithLetter, type IsimSehirView } from './types'

const DEBOUNCE_MS = 300
/** Under this much time left (or once someone said "Bitti!") every keystroke goes out at once. */
const HURRY_MS = 3000

/**
 * The writing stage, built for a phone: the letter, the clock and "Bitti!" stay in a sticky bar at the top
 * (the keyboard covers the bottom of the screen on iOS), Enter jumps to the next field, and every answer
 * reaches the server shortly after typing so nothing is lost if the connection drops.
 */
export function IsimSehirWriting({ view }: { view: IsimSehirView }) {
  const act = useGameAction()
  const { user } = useAuth()
  const { status } = useRealtime()
  const letter = view.letter ?? ''
  const categories = view.settings.categories
  const left = useCountdown(view.remainingMs, view)
  const seconds = Math.ceil(left / 1000)
  useWakeLock(true)

  const [values, setValues] = useState<Record<string, string>>(() => ({ ...view.mine }))
  const [focused, setFocused] = useState<string | null>(null)
  const timers = useRef(new Map<string, ReturnType<typeof setTimeout>>())
  /** Categories whose latest text the server hasn't confirmed yet (in flight, or failed while offline). */
  const unsent = useRef(new Set<string>())
  const latest = useRef(values) // what was typed, for sends that fire after a render
  useEffect(() => {
    latest.current = values
  }, [values])
  const inputs = useRef<(HTMLInputElement | null)[]>([])

  // A new round starts with empty fields.
  const round = useRef(view.round)
  useEffect(() => {
    if (round.current === view.round) return
    round.current = view.round
    timers.current.forEach(clearTimeout)
    timers.current.clear()
    unsent.current.clear()
    setValues({ ...view.mine })
  }, [view.round, view.mine])

  // The server's copy fills the fields (e.g. after a reconnect), except the one being typed in
  // and any the server hasn't confirmed yet.
  useEffect(() => {
    setValues((prev) => {
      const next = { ...prev }
      for (const c of categories) {
        if (c === focused || timers.current.has(c) || unsent.current.has(c)) continue
        next[c] = view.mine[c] ?? ''
      }
      return next
    })
    // eslint-disable-next-line react-hooks/exhaustive-deps -- only when the server's copy changes
  }, [view.mine])

  const send = useCallback(
    async (category: string) => {
      const t = timers.current.get(category)
      if (t) clearTimeout(t)
      timers.current.delete(category)
      const text = latest.current[category] ?? ''
      unsent.current.add(category)
      const ok = await act('answer', { round: view.round, category, text })
      if (ok && (latest.current[category] ?? '') === text) unsent.current.delete(category)
      return ok
    },
    [act, view.round],
  )

  // Back online: send again whatever didn't get through.
  useEffect(() => {
    if (status === 'connected') for (const c of [...unsent.current]) void send(c)
  }, [status, send])

  const flushAll = useCallback(() => Promise.all([...timers.current.keys()].map(send)), [send])

  // Going to the background (switching apps, locking the phone) sends what is pending right away.
  useEffect(() => {
    const onHide = () => {
      if (document.visibilityState === 'hidden') void flushAll()
    }
    document.addEventListener('visibilitychange', onHide)
    return () => document.removeEventListener('visibilitychange', onHide)
  }, [flushAll])

  useEffect(() => () => timers.current.forEach(clearTimeout), [])

  function change(category: string, text: string) {
    setValues((v) => ({ ...v, [category]: text }))
    latest.current = { ...latest.current, [category]: text }
    if (view.final || left <= HURRY_MS) {
      void send(category)
      return
    }
    const t = timers.current.get(category)
    if (t) clearTimeout(t)
    timers.current.set(
      category,
      setTimeout(() => void send(category), DEBOUNCE_MS),
    )
  }

  function onKeyDown(e: KeyboardEvent<HTMLInputElement>, i: number) {
    if (e.key !== 'Enter') return
    e.preventDefault()
    const next = inputs.current[i + 1]
    if (next) next.focus()
    else e.currentTarget.blur()
  }

  // Vibrate once when someone says "Bitti!".
  const wasFinal = useRef(view.final)
  useEffect(() => {
    if (view.final && !wasFinal.current) navigator.vibrate?.(200)
    wasFinal.current = view.final
  }, [view.final])

  const allValid = categories.every((c) => startsWithLetter(values[c] ?? '', letter))

  async function done() {
    await flushAll()
    await act('done', { round: view.round })
  }

  return (
    <div className="flex flex-col gap-4 pb-8">
      <header
        className={`piece sticky top-2 z-10 flex items-center gap-3 p-3 transition-colors ${
          view.final ? 'bg-brick text-card' : 'bg-card'
        }`}
      >
        <span
          aria-label="Harf"
          className="grid size-16 shrink-0 place-items-center rounded-[10px] border-2 border-ink bg-mustard font-display text-4xl font-black text-ink"
        >
          {letter}
        </span>
        <div className="flex min-w-0 flex-1 flex-col">
          <span className="text-sm">
            Tur {view.round}/{view.settings.rounds}
          </span>
          <span aria-label="Kalan süre" className="font-display text-3xl font-black tabular-nums">
            {seconds}
          </span>
        </div>
        {view.isPlayer && (
          <Button variant="primary" className="min-h-14 px-6 text-lg" disabled={!allValid} onClick={done}>
            Bitti!
          </Button>
        )}
      </header>

      {view.final && <p className="text-center font-semibold text-brick">Biri bitirdi, son saniyeler!</p>}

      {view.isPlayer ? (
        <form className="flex flex-col gap-3" onSubmit={(e) => e.preventDefault()}>
          {categories.map((c, i) => {
            const text = values[c] ?? ''
            const wrong = text.trim().length > 0 && !startsWithLetter(text, letter)
            const id = `is-${c}`
            return (
              <div key={c} className="flex flex-col gap-1">
                <label htmlFor={id} className="font-semibold">
                  {labelOf(c)}
                </label>
                <input
                  id={id}
                  ref={(el) => {
                    inputs.current[i] = el
                  }}
                  value={text}
                  maxLength={MAX_ANSWER}
                  autoCapitalize="words"
                  autoComplete="off"
                  autoCorrect="off"
                  spellCheck={false}
                  enterKeyHint={i === categories.length - 1 ? 'done' : 'next'}
                  aria-invalid={wrong}
                  onChange={(e) => change(c, e.target.value)}
                  onKeyDown={(e) => onKeyDown(e, i)}
                  onFocus={(e) => {
                    setFocused(c)
                    e.currentTarget.scrollIntoView?.({ block: 'center', behavior: 'smooth' })
                  }}
                  onBlur={() => {
                    setFocused(null)
                    if (timers.current.has(c) || unsent.current.has(c)) void send(c)
                  }}
                  className={`min-h-12 scroll-mt-28 rounded-[10px] border-2 bg-card px-3 text-base ${
                    wrong ? 'border-brick' : 'border-ink'
                  }`}
                />
                {wrong && <span className="text-sm font-semibold text-brick">{letter} ile başlamalı</span>}
              </div>
            )
          })}
        </form>
      ) : (
        <p className="text-center text-ink-soft">Bu turu izliyorsun.</p>
      )}

      <section aria-label="Kim nerede" className="flex flex-wrap gap-2">
        {view.players.map((p) => (
          <span
            key={p.user.id}
            className={`rounded-full border-2 border-ink px-3 py-1 text-sm ${p.user.id === user?.id ? 'bg-mustard' : 'bg-card'}`}
          >
            {`${p.user.username} ${view.filled[p.user.id] ?? 0}/${categories.length}`}
          </span>
        ))}
      </section>
    </div>
  )
}
