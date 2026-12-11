import { useEffect, useLayoutEffect, useRef, useState, type FormEvent } from 'react'
import { useAuth } from '../../lib/auth'
import { useCountdown } from '../useCountdown'
import { useGameAction } from '../useGameAction'
import { useWakeLock } from '../useWakeLock'
import { Button } from '../../ui/Button'
import { AnswerSlots, Feed, LetterTiles, Standings } from './parts'
import { SolvedBanner } from './SolvedBanner'
import { HURRY_MS, MAX_GUESS, ROUND_MS, type KarisikView } from './types'
import { useViewportHeight } from './useViewportHeight'

/** Below this the column takes the whole screen and the page scrolls it into place. */
const MIN_COLUMN = 440

/**
 * One word: the letters and answer boxes in a card on top, the guess feed in the middle (the only part that
 * scrolls) and the guess box at the bottom. The column is as tall as the visible screen, so the phone keyboard
 * never pushes the card or the box out of sight.
 */
export function KarisikRound({ view }: { view: KarisikView }) {
  const { user } = useAuth()
  const act = useGameAction()
  const left = useCountdown(view.remainingMs, view)
  const cool = useCountdown(view.cooldownMs, view)
  // What I typed belongs to one word: a new word starts with an empty box.
  const [typed, setTyped] = useState({ round: view.round, text: '' })
  const text = typed.round === view.round ? typed.text : ''
  const setText = (t: string) => setTyped({ round: view.round, text: t })
  const [busy, setBusy] = useState(false)
  const box = useRef<HTMLInputElement>(null)
  const root = useRef<HTMLDivElement>(null)
  const vh = useViewportHeight()
  const [top, setTop] = useState(0)
  const [below, setBelow] = useState(0)
  useWakeLock(true)

  useLayoutEffect(() => {
    const el = root.current
    if (!el) return
    setTop(el.getBoundingClientRect().top + window.scrollY)
    setBelow(spaceBelow(el))
  }, [vh])
  // The page fits the screen exactly, the room's own links below included, so nothing but the feed scrolls.
  const fit = vh - top - below
  const height = fit >= MIN_COLUMN ? fit : vh
  // With the keyboard open the column is the whole visible screen: line it up with it.
  const align = () => {
    if (height === vh) root.current?.scrollIntoView?.({ block: 'end' })
  }
  // A column as tall as the screen stays lined up with it: when the keyboard opens or closes, and when the word
  // ends (the box goes, the keyboard closes and the next button takes its place at the bottom).
  useLayoutEffect(() => {
    if (height === vh) root.current?.scrollIntoView?.({ block: 'end' })
  }, [height, vh, view.stage])

  const playing = view.stage === 'playing'
  const canType = playing && view.isPlayer
  // A new word: the cursor is ready in the box (desktop and Android also open the keyboard).
  useEffect(() => {
    if (canType) box.current?.focus({ preventScroll: true })
  }, [canType, view.round])
  const hurry = playing && left <= HURRY_MS
  const dimIndex = view.hint && view.scrambled ? [...view.scrambled].indexOf(view.hint) : -1
  const points = view.hint ? view.length - 1 : view.length
  const ready = text.trim() !== '' && cool === 0
  const last = view.round >= view.settings.words
  const solver = view.solved && view.players.find((p) => p.user.id === view.solved?.user)?.user.username

  async function next() {
    if (busy) return
    setBusy(true)
    try {
      await act('next', { round: view.round })
    } finally {
      setBusy(false)
    }
  }

  function send(e: FormEvent) {
    e.preventDefault()
    box.current?.focus({ preventScroll: true })
    if (!ready) return
    const guess = text.trim()
    const round = view.round
    setText('')
    // A refused guess ("Biraz bekle.") comes back so it can be sent again; nothing new was typed meanwhile.
    void act('guess', { round, text: guess }).then((ok) => {
      if (!ok) setTyped((t) => (t.round === round && t.text === '' ? { round, text: guess } : t))
    })
  }

  return (
    <div ref={root} className="flex flex-col gap-3" style={{ height }}>
      <section className="piece flex shrink-0 touch-none flex-col gap-3 p-4">
        <div className="flex items-center gap-3">
          <p className="text-sm font-semibold text-ink-soft">
            Kelime {view.round}/{view.settings.words}
          </p>
          <div className="h-2 flex-1 overflow-hidden rounded-full bg-paper">
            <div
              className={`h-full rounded-full transition-[width] duration-200 ease-linear ${hurry ? 'bg-brick' : 'bg-felt'}`}
              style={{ width: `${Math.min(100, (left / ROUND_MS) * 100)}%` }}
            />
          </div>
          <span role="timer" aria-label="Kalan süre" className={`w-7 text-right font-bold tabular-nums ${hurry ? 'text-brick' : ''}`}>
            {Math.ceil(left / 1000)}
          </span>
        </div>
        {view.scrambled && <LetterTiles letters={view.scrambled} dimIndex={dimIndex >= 0 ? dimIndex : undefined} />}
        <AnswerSlots length={view.length} word={view.word} hint={view.hint} />
        {playing ? (
          <p className="text-center text-sm text-ink-soft">Şimdi bilen {points} puan alır</p>
        ) : view.solved ? (
          <p className="text-center text-sm font-semibold text-felt">
            {solver} bildi, +{view.solved.points}
          </p>
        ) : (
          <p className="text-center font-semibold">Kelime: {view.word}</p>
        )}
      </section>

      <Feed rows={view.feed} players={view.players} meId={user?.id} timedOut={view.stage !== 'playing' && !view.solved} />

      {canType ? (
        <form onSubmit={send} className="flex shrink-0 gap-2 pb-[max(0.25rem,env(safe-area-inset-bottom))]">
          <input
            ref={box}
            aria-label="Tahmin"
            value={text}
            onChange={(e) => setText(e.target.value)}
            onFocus={() => setTimeout(align, 300)}
            maxLength={MAX_GUESS}
            autoCapitalize="none"
            autoCorrect="off"
            spellCheck={false}
            autoComplete="off"
            enterKeyHint="send"
            placeholder="Tahminini yaz"
            className="piece min-h-12 min-w-0 flex-1 px-3 text-lg"
          />
          <button
            type="submit"
            disabled={!ready}
            onMouseDown={(e) => e.preventDefault()}
            className="piece press relative min-h-12 overflow-hidden bg-felt! px-4 font-semibold text-card disabled:opacity-60"
          >
            {cool > 0 && (
              <span
                aria-hidden
                className="absolute inset-y-0 left-0 bg-ink/25 transition-[width] duration-200 ease-linear"
                style={{ width: `${Math.min(100, (cool / 1000) * 100)}%` }}
              />
            )}
            <span className="relative">Gönder</span>
          </button>
        </form>
      ) : playing ? (
        <p className="shrink-0 text-center text-sm text-ink-soft">İzliyorsun</p>
      ) : (
        <div className="flex shrink-0 flex-col gap-2 pb-[max(0.25rem,env(safe-area-inset-bottom))]">
          <Standings players={view.players} compact />
          {view.isHost ? (
            <Button variant="primary" disabled={busy} onClick={next}>
              {last ? 'Sonuçları gör' : 'Sonraki kelime'}
            </Button>
          ) : (
            <p className="text-center text-sm text-ink-soft">Oda sahibi sonraki kelimeye geçecek.</p>
          )}
        </div>
      )}
      <SolvedBanner stage={view.stage} solved={view.solved} players={view.players} />
    </div>
  )
}

/** What the page puts under the round column: the room's links, gaps and padding (fixed layers do not count). */
function spaceBelow(el: HTMLElement) {
  const parent = el.parentElement
  if (!parent) return 0
  const gap = parseFloat(getComputedStyle(parent).rowGap) || 0
  let space = 0
  for (let n = el.nextElementSibling; n; n = n.nextElementSibling) {
    if (getComputedStyle(n).position === 'fixed') continue
    const box = n.getBoundingClientRect().height
    if (box > 0) space += box + gap
  }
  let up: HTMLElement | null = parent
  while (up && up !== document.body) {
    space += parseFloat(getComputedStyle(up).paddingBottom) || 0
    up = up.parentElement
  }
  return space
}
