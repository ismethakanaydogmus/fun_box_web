import { useEffect, useLayoutEffect, useRef, useState, type ReactNode } from 'react'
import type { UserDto } from '../../lib/types'
import { Avatar } from '../../ui/Avatar'
import { Button } from '../../ui/Button'
import type { FeedRow, KarisikPlayerView } from './types'

/** A setup chip: dark when chosen. */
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

const upper = (s: string) => s.toLocaleUpperCase('tr-TR')

/** Tile edge: up to 9 tiles fit a 320px column. */
const tileGrid = (n: number) => ({ gridTemplateColumns: `repeat(${n}, minmax(0, 2.75rem))` })

/** The scrambled letters as game tiles; the hinted one is shown faded. */
export function LetterTiles({ letters, dimIndex }: { letters: string; dimIndex?: number }) {
  return (
    <ul aria-label="Karışık harfler" className="grid justify-center gap-1.5" style={tileGrid(letters.length)}>
      {[...letters].map((c, i) => {
        const dim = i === dimIndex
        return (
          <li
            key={i}
            data-dim={dim}
            className={`grid aspect-square place-items-center rounded-lg border-2 border-ink bg-mustard font-display text-[1.6rem] leading-none font-bold text-ink shadow-[2px_2px_0_var(--color-ink)] transition-opacity ${dim ? 'opacity-35' : ''}`}
          >
            {upper(c)}
          </li>
        )
      })}
    </ul>
  )
}

/** One box per letter: all filled once the word is known, else only the hint. */
export function AnswerSlots({ length, word, hint }: { length: number; word?: string | null; hint?: string | null }) {
  const letter = (i: number) => (word ? word[i] : i === 0 ? hint : null) ?? null
  return (
    <ul aria-label="Cevap" className="grid justify-center gap-1.5" style={tileGrid(length)}>
      {Array.from({ length }, (_, i) => {
        const c = letter(i)
        return (
          <li
            key={i}
            aria-label={c ? upper(c) : 'boş'}
            className={`grid aspect-square place-items-center rounded-lg font-display text-xl leading-none font-bold ${
              c ? 'border-2 border-ink bg-card' : 'border-2 border-dashed border-ink-soft/60 bg-paper'
            } ${word ? 'text-felt' : ''}`}
          >
            {c ? upper(c) : ''}
          </li>
        )
      })}
    </ul>
  )
}

/**
 * The round's guesses, oldest first, scrolling inside itself. While I am at the bottom it follows the newest
 * guess (also when it gets shorter, as the keyboard opens); scrolled up to read older ones, it stays put and
 * offers a button back to the newest. My own guess always brings me down.
 */
export function Feed({
  rows,
  players,
  meId,
  timedOut = false,
}: {
  rows: FeedRow[]
  players: KarisikPlayerView[]
  meId: string | undefined
  timedOut?: boolean
}) {
  const ref = useRef<HTMLDivElement>(null)
  const atBottom = useRef(true)
  const [unseen, setUnseen] = useState(false)
  const last = rows.at(-1)
  const toBottom = () => {
    const el = ref.current
    if (el) el.scrollTop = el.scrollHeight
    atBottom.current = true
    setUnseen(false)
  }
  useLayoutEffect(() => {
    if (atBottom.current || last?.user === meId) toBottom()
    // eslint-disable-next-line react/set-state-in-effect -- answers where the list is scrolled, which only the DOM knows
    else if (last) setUnseen(true)
  }, [last?.id, timedOut]) // eslint-disable-line react-hooks/exhaustive-deps -- once per new row
  useEffect(() => {
    const el = ref.current
    if (!el || typeof ResizeObserver === 'undefined') return
    const ro = new ResizeObserver(() => {
      if (atBottom.current) el.scrollTop = el.scrollHeight
    })
    ro.observe(el)
    return () => ro.disconnect()
  }, [])
  function onScroll() {
    const el = ref.current
    if (!el) return
    atBottom.current = el.scrollTop + el.clientHeight >= el.scrollHeight - 8
    if (atBottom.current) setUnseen(false)
  }
  const who = (id: string): UserDto | undefined => players.find((p) => p.user.id === id)?.user

  return (
    <div className="relative flex min-h-0 flex-1 flex-col">
    <div ref={ref} role="log" aria-label="Tahminler" onScroll={onScroll} className="min-h-0 flex-1 overflow-y-auto overscroll-contain px-1 py-2">
      {rows.length === 0 && !timedOut && <p className="py-6 text-center text-sm text-ink-soft">Tahminler burada görünecek.</p>}
      <ul className="flex flex-col gap-1.5">
        {rows.map((r) => {
          const u = who(r.user)
          const mine = r.user === meId
          return (
            <li
              key={r.id}
              data-mine={mine}
              data-correct={r.correct}
              className={`flex flex-wrap items-center gap-x-2 gap-y-0.5 rounded-xl px-2.5 py-1.5 ${
                r.correct ? 'border-2 border-ink bg-felt text-card' : mine ? 'bg-card/80' : ''
              }`}
            >
              {u && <Avatar user={u} size={24} />}
              <span className={`shrink-0 text-sm font-semibold ${r.correct ? '' : 'text-ink-soft'}`}>{u?.username ?? '?'}</span>
              <span aria-hidden className={r.correct ? '' : 'text-ink-soft'}>
                →
              </span>
              <span className={`min-w-0 flex-1 font-medium ${r.correct ? 'break-all' : 'truncate'}`}>{r.text}</span>
              {r.correct && <span className="ml-auto shrink-0 text-sm font-bold">✓ doğru bildi, +{r.points}</span>}
            </li>
          )
        })}
        {timedOut && (
          <li className="rounded-xl border-2 border-dashed border-ink-soft/60 px-2.5 py-1.5 text-center text-sm font-semibold text-ink-soft">
            Süre doldu
          </li>
        )}
      </ul>
    </div>
      {unseen && (
        <button
          type="button"
          aria-label="En yeni tahminler"
          onClick={toBottom}
          className="piece press absolute bottom-2 left-1/2 -translate-x-1/2 rounded-full bg-ink! px-4 py-1.5 text-sm font-semibold text-card"
        >
          En yeni tahminler <span aria-hidden>↓</span>
        </button>
      )}
    </div>
  )
}

/** Highest first; equal totals share a place. */
export function Standings({ players, winners = [], compact = false }: { players: KarisikPlayerView[]; winners?: string[]; compact?: boolean }) {
  const ranked = [...players].sort((a, b) => b.total - a.total)
  return (
    <ol aria-label="Sıralama" className={compact ? 'flex max-h-[4.5rem] flex-wrap justify-center gap-1.5 overflow-y-auto' : 'flex flex-col gap-2'}>
      {ranked.map((p) => {
        const place = 1 + ranked.filter((o) => o.total > p.total).length
        const label = `${place}. ${p.user.username}, ${p.total} puan`
        return compact ? (
          <li key={p.user.id} aria-label={label} className="flex shrink-0 items-center gap-1.5 rounded-full border-2 border-ink bg-card py-0.5 pr-3 pl-0.5 text-sm">
            <Avatar user={p.user} size={24} dim={!p.connected} />
            <span className="font-semibold">{p.user.username}</span>
            <span className="font-bold tabular-nums">{p.total}</span>
          </li>
        ) : (
          <li key={p.user.id} aria-label={label} className={`piece flex items-center gap-3 p-3 ${winners.includes(p.user.id) ? 'bg-mustard' : ''}`}>
            <span className="w-6 text-center font-display text-xl font-black">{place}</span>
            <Avatar user={p.user} size={32} dim={!p.connected} />
            <span className="min-w-0 flex-1 truncate font-semibold">{p.user.username}</span>
            <span className="w-12 text-right font-display text-2xl font-black tabular-nums">{p.total}</span>
          </li>
        )
      })}
    </ol>
  )
}
