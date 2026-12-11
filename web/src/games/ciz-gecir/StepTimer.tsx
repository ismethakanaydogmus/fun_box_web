import { useGameAction } from '../useGameAction'
import { stepSeconds } from './timing'
import type { CizView, StepKind } from './types'

const KIND: Record<StepKind, string> = { write: 'Yazma', draw: 'Çizim', describe: 'Tahmin' }

/** Which step this is and how long is left: a bar that empties, red in the last 10 seconds. */
export function StepTimer({ view, left }: { view: CizView; left: number }) {
  const act = useGameAction()
  const kind = view.kind ?? 'write'
  const total = stepSeconds(view.settings.pace, kind)
  const untimed = total === null
  const hurry = !untimed && left <= 10_000

  return (
    <div className="flex flex-col gap-1.5">
      <div className="flex items-center justify-between gap-3 text-sm">
        <span className="font-semibold">{`Adım ${view.step + 1}/${view.steps}, ${KIND[kind]}`}</span>
        <span role="timer" aria-label="Kalan süre" className={`font-bold tabular-nums ${hurry ? 'text-brick' : ''}`}>
          {untimed ? (view.remainingMs === 0 ? 'Bitiyor' : 'Süresiz') : Math.ceil(left / 1000)}
        </span>
      </div>
      {!untimed && (
        <div className="h-2 overflow-hidden rounded-full border-2 border-ink bg-card">
          <div
            className={`h-full transition-[width] duration-300 ease-linear ${hurry ? 'bg-brick' : 'bg-felt'}`}
            style={{ width: `${Math.max(0, Math.min(100, (left / (total * 1000)) * 100))}%` }}
          />
        </div>
      )}
      {untimed && view.isHost && view.remainingMs === null && (
        <button type="button" className="self-end text-sm underline underline-offset-2" onClick={() => act('endStep', { step: view.step })}>
          Turu bitir
        </button>
      )}
    </div>
  )
}
