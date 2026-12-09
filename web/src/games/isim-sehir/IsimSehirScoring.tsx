import { useState } from 'react'
import { useAuth } from '../../lib/auth'
import { Button } from '../../ui/Button'
import { useCountdown } from '../useCountdown'
import { useGameAction } from '../useGameAction'
import { useWakeLock } from '../useWakeLock'
import { labelOf, type AnswerRow, type IsimSehirView } from './types'

const POINTS = [10, 5, 0]

/**
 * Answers are open: each player scores their own valid answers 10 / 5 / 0, and everyone sees what each gave.
 * What the player acts on comes first; the "finish" button sits at the bottom where the thumb is (no keyboard here).
 */
export function IsimSehirScoring({ view }: { view: IsimSehirView }) {
  const act = useGameAction()
  const { user } = useAuth()
  const left = useCountdown(view.remainingMs, view)
  useWakeLock(true)
  const board = view.board ?? []
  const names = new Map(view.players.map((p) => [p.user.id, p.user.username]))
  const done = !!user && view.finished.includes(user.id)

  // Taps show at once; the server's copy takes over when it arrives.
  const [picked, setPicked] = useState<Record<string, number>>({})
  const myRows = board.map((b) => ({ category: b.category, row: b.rows.find((r) => r.user === user?.id) }))
  const pointsOf = (category: string, row?: AnswerRow) => picked[category] ?? row?.points ?? null
  const unscored = myRows.filter(({ category, row }) => row?.valid && pointsOf(category, row) === null).length
  const total = myRows.reduce((sum, { category, row }) => sum + (row?.valid ? (pointsOf(category, row) ?? 0) : 0), 0)

  function score(category: string, points: number) {
    setPicked((p) => ({ ...p, [category]: points }))
    void act('score', { round: view.round, category, points })
  }

  return (
    <div className="flex flex-col gap-5 pb-4">
      <header className="piece sticky top-2 z-10 flex items-center gap-3 bg-card p-3">
        <span className="grid size-12 shrink-0 place-items-center rounded-[10px] border-2 border-ink bg-mustard font-display text-2xl font-black">
          {view.letter}
        </span>
        <h2 className="flex-1 text-xl font-bold">Puanlama</h2>
        <span aria-label="Kalan süre" className="font-display text-2xl font-black tabular-nums">
          {Math.ceil(left / 1000)}
        </span>
      </header>

      {view.isPlayer && (
        <section aria-label="Senin cevapların" className="flex flex-col gap-3">
          <h3 className="text-lg font-bold">Senin cevapların</h3>
          <p className="text-sm text-ink-soft">Yalnız sen yazdıysan 10, başkası da yazdıysa 5, uymuyorsa 0.</p>
          {myRows.map(({ category, row }) => (
            <div key={category} className="piece flex flex-col gap-2 bg-card p-3">
              <div className="flex items-baseline gap-2">
                <span className="text-sm font-semibold text-ink-soft">{labelOf(category)}</span>
                <span className="min-w-0 flex-1 truncate text-lg font-semibold">{row?.text ?? 'boş'}</span>
                {row && row.same > 1 && (
                  <span className="shrink-0 rounded-full bg-mustard px-2 text-sm font-semibold">{row.same} kişi yazdı</span>
                )}
              </div>
              {row?.valid ? (
                <div role="radiogroup" aria-label={`${labelOf(category)} puanı`} className="grid grid-cols-3 gap-2">
                  {POINTS.map((n) => {
                    const on = pointsOf(category, row) === n
                    return (
                      <button
                        key={n}
                        type="button"
                        role="radio"
                        aria-checked={on}
                        disabled={done}
                        onClick={() => score(category, n)}
                        className={`piece press min-h-14 rounded-[10px] font-display text-2xl font-black disabled:opacity-60 ${
                          on ? 'bg-ink text-card' : 'bg-card'
                        }`}
                      >
                        {n}
                      </button>
                    )
                  })}
                </div>
              ) : (
                <span className="text-sm text-ink-soft">0 · puanlanamaz</span>
              )}
            </div>
          ))}
        </section>
      )}

      <section aria-label="Herkesin cevapları" className="flex flex-col gap-3">
        <h3 className="text-lg font-bold">Herkesin cevapları</h3>
        {board.map((b) => (
          <section key={b.category} aria-label={labelOf(b.category)} className="piece bg-card p-3">
            <h4 className="mb-1 font-semibold">{labelOf(b.category)}</h4>
            <ul className="flex flex-col">
              {b.rows.map((r) => {
                const name = names.get(r.user) ?? ''
                return (
                  <li key={r.user} className="flex items-center gap-2 border-t border-ink/10 py-2 first:border-0">
                    <span className="w-20 shrink-0 truncate text-sm text-ink-soft">{name}</span>
                    <span className={`min-w-0 flex-1 truncate ${r.valid ? '' : 'text-ink-soft line-through'}`}>{r.text ?? '—'}</span>
                    {r.same > 1 && <span className="shrink-0 rounded-full bg-mustard px-2 text-xs font-semibold">{r.same}</span>}
                    <span aria-label={`${name} puanı`} className="w-8 shrink-0 text-right font-display text-lg font-black tabular-nums">
                      {r.points ?? '…'}
                    </span>
                  </li>
                )
              })}
            </ul>
          </section>
        ))}
      </section>

      {view.isPlayer && (
        <div className="sticky bottom-0 -mx-1 bg-gradient-to-t from-paper via-paper/90 px-1 pt-3 pb-[max(1rem,env(safe-area-inset-bottom))]">
          {done ? (
            <p className="piece bg-card p-3 text-center font-semibold">Diğerleri bekleniyor</p>
          ) : (
            <Button
              variant="primary"
              className="w-full"
              disabled={unscored > 0}
              onClick={() => act('finishScoring', { round: view.round })}
            >
              {`Puanlamayı bitir (${total})`}
            </Button>
          )}
        </div>
      )}
    </div>
  )
}
