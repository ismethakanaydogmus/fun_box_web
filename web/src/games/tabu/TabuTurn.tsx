import { useEffect, useRef } from 'react'
import { Button } from '../../ui/Button'
import { useCountdown } from '../useCountdown'
import { useGameAction } from '../useGameAction'
import { ScoreStrip } from './parts'
import { TabuCard } from './TabuCard'
import type { TabuView } from './types'

/** A running turn, from where this player sits: narrator, opponent (Tabu button), teammate (masked card) or spectator. */
export function TabuTurn({ view }: { view: TabuView }) {
  const t = view.turn!
  const act = useGameAction()
  const left = useCountdown(t.paused ? 0 : t.remainingMs, view)
  const seconds = Math.ceil((t.paused ? t.remainingMs : left) / 1000)
  const team = view.teams[t.team]

  const taboo = useRef(t.taboo)
  useEffect(() => {
    if (t.role === 'narrator' && t.taboo > taboo.current) navigator.vibrate?.(200)
    taboo.current = t.taboo
  }, [t.taboo, t.role])

  const say = {
    narrator: 'Sen anlatıyorsun.',
    opponent: `${t.narrator.username} anlatıyor. Yasaklı kelime geçerse bas.`,
    teammate: `${t.narrator.username} anlatıyor.`,
    spectator: 'Oyun devam ediyor, bu eli izliyorsun.',
  }[t.role]

  return (
    <div className="flex flex-col gap-5 pb-28">
      <ScoreStrip teams={view.teams} active={t.team} />

      <section className="flex items-center gap-4">
        <div
          aria-label="Kalan süre"
          className={`piece grid size-20 shrink-0 place-items-center rounded-full font-display text-4xl font-black tabular-nums ${
            seconds <= 10 && !t.paused ? 'bg-brick text-card' : 'bg-mustard'
          }`}
        >
          {seconds}
        </div>
        <div className="flex flex-col gap-0.5">
          {t.role === 'teammate' && <p className="font-display text-2xl font-bold">Tahmin et!</p>}
          <p className={t.role === 'teammate' ? 'text-ink-soft' : 'font-semibold'}>{say}</p>
          <p className="text-sm text-ink-soft">
            {team?.name}: {t.correct} doğru, {t.passed} pas, {t.taboo} tabu
          </p>
        </div>
      </section>

      {t.paused && <p className="rounded-[10px] border-2 border-ink bg-mustard px-3 py-2 font-semibold">Anlatıcının bağlantısı koptu, süre durdu.</p>}

      {t.card && <TabuCard key={t.seq} card={t.card} />}

      {t.role === 'narrator' && (
        <div className="fixed inset-x-0 bottom-0 z-30 mx-auto grid max-w-md grid-cols-[1fr_1.6fr] gap-3 px-5 pb-4">
          <Button className="min-h-16 text-lg" disabled={t.passesLeft === 0} onClick={() => act('pass', { seq: t.seq })}>
            Pas ({t.passesLeft})
          </Button>
          <Button variant="primary" className="min-h-16 text-2xl" onClick={() => act('correct', { seq: t.seq })}>
            Doğru
          </Button>
        </div>
      )}
      {t.role === 'opponent' && (
        <div className="fixed inset-x-0 bottom-0 z-30 mx-auto max-w-md px-5 pb-4">
          <Button variant="danger" className="min-h-20 w-full text-3xl" onClick={() => act('taboo', { seq: t.seq })}>
            Tabu!
          </Button>
        </div>
      )}
    </div>
  )
}
