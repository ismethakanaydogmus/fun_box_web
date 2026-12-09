import { colorOf, type TeamView, type TurnSummary } from './types'

/** Team scores, in team order, each with its color. */
export function ScoreStrip({ teams, active }: { teams: TeamView[]; active?: number }) {
  return (
    <ul aria-label="Puanlar" className="grid grid-cols-2 gap-2">
      {teams.map((t, i) => {
        const c = colorOf(t)
        return (
          <li
            key={i}
            className={`flex items-center justify-between gap-2 rounded-[10px] border-2 border-ink px-3 py-1.5 ${c.bg} ${c.text} ${
              active === i ? 'shadow-piece' : 'opacity-90'
            }`}
          >
            <span className="truncate font-semibold">{t.name}</span>
            <span className="font-display text-2xl font-black tabular-nums">{t.score}</span>
          </li>
        )
      })}
    </ul>
  )
}

const points = (n: number) => `${n > 0 ? '+' : ''}${n} puan`

function WordList({ label, words, tone }: { label: string; words: string[]; tone: string }) {
  if (words.length === 0) return null
  return (
    <div className="flex flex-col gap-1">
      <h4 className="text-sm font-semibold text-ink-soft">{label}</h4>
      <ul aria-label={label} className="flex flex-wrap gap-1.5">
        {words.map((w, i) => (
          <li key={i} className={`rounded-full border-2 border-ink px-2.5 py-0.5 text-sm font-semibold ${tone}`}>
            {w}
          </li>
        ))}
      </ul>
    </div>
  )
}

/** What happened in a turn: known, passed, taboo, and the card the time ran out on (no points). */
export function TurnSummaryCard({ summary, teams }: { summary: TurnSummary; teams: TeamView[] }) {
  const title = `${summary.narrator.username} anlattı`
  return (
    <section aria-label={title} className="piece flex flex-col gap-3 p-4">
      <div className="flex items-baseline justify-between gap-3">
        <h3 className="text-lg font-bold">{title}</h3>
        <span className="font-display text-xl font-black tabular-nums">{points(summary.points)}</span>
      </div>
      <p className="-mt-2 text-sm text-ink-soft">{teams[summary.team]?.name}</p>
      <WordList label="Bilinen" words={summary.correct} tone="bg-felt text-card" />
      <WordList label="Pas" words={summary.passed} tone="bg-card" />
      <WordList label="Tabu" words={summary.taboo} tone="bg-brick text-card" />
      <WordList label="Süre bitti" words={summary.timedOut ? [summary.timedOut] : []} tone="bg-paper" />
    </section>
  )
}
