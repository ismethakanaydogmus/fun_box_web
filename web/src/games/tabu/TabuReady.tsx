import { Avatar } from '../../ui/Avatar'
import { Button } from '../../ui/Button'
import { useGameAction } from '../useGameAction'
import { ScoreStrip, TurnSummaryCard } from './parts'
import { colorOf, type TabuView } from './types'

/** Between turns: what the last turn scored, and the next narrator's "Hazırım" that starts the clock. */
export function TabuReady({ view }: { view: TabuView }) {
  const r = view.ready!
  const act = useGameAction()
  const team = view.teams[r.team]
  return (
    <div className="flex flex-col gap-5">
      <div className="flex items-baseline justify-between">
        <h2 className="text-2xl font-bold">Tur {view.round}</h2>
        <span className="text-sm text-ink-soft">{view.settings.goal === 'score' ? `${view.settings.target} puana kadar` : `${view.settings.target} tur`}</span>
      </div>
      <ScoreStrip teams={view.teams} active={r.team} />

      {r.last && <TurnSummaryCard summary={r.last} teams={view.teams} />}

      <section className="flex flex-col items-center gap-3 pt-2 text-center">
        <Avatar user={r.narrator} size={64} />
        {r.isMe ? (
          <>
            <p className="text-lg font-semibold">Sıra sende. Hazır olunca bas, süre başlasın.</p>
            <Button variant="primary" className="min-h-16 w-full text-2xl" onClick={() => act('ready')}>
              Hazırım
            </Button>
          </>
        ) : (
          <>
            <p className="text-lg font-semibold">Sıradaki anlatıcı: {r.narrator.username}</p>
            {team && (
              <span className={`rounded-full border-2 border-ink px-3 py-0.5 text-sm font-semibold ${colorOf(team).bg} ${colorOf(team).text}`}>
                {team.name}
              </span>
            )}
          </>
        )}
      </section>
    </div>
  )
}
