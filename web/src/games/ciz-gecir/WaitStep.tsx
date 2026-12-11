import { Avatar } from '../../ui/Avatar'
import { Button } from '../../ui/Button'
import { useCountdown } from '../useCountdown'
import { useGameAction } from '../useGameAction'
import { StepTimer } from './StepTimer'
import type { CizView } from './types'

/** After "Bitti": who else is done, and a way back in while the step lasts. */
export function WaitStep({ view }: { view: CizView }) {
  const act = useGameAction()
  const left = useCountdown(view.remainingMs ?? 0, view)
  const done = new Set(view.done)

  return (
    <div className="flex flex-col gap-5 pb-4">
      <StepTimer view={view} left={left} />
      <div className="flex flex-col items-center gap-1 pt-4 text-center">
        <h2 className="text-2xl font-bold">Bitti! Diğerleri bekleniyor</h2>
        <p className="text-lg font-semibold tabular-nums">{`${view.done.length}/${view.players.length} hazır`}</p>
      </div>
      <ul aria-label="Oyuncular" className="grid grid-cols-3 gap-3 sm:grid-cols-4">
        {view.players.map((u) => (
          <li key={u.id} className="flex flex-col items-center gap-1 text-sm" aria-label={`${u.username}${done.has(u.id) ? ', hazır' : ''}`}>
            <span className="relative">
              <Avatar user={u} size={52} dim={!done.has(u.id)} />
              {done.has(u.id) && (
                <span aria-hidden="true" className="absolute -right-1 -bottom-1 grid h-6 w-6 place-items-center rounded-full border-2 border-ink bg-felt text-xs text-card">
                  ✓
                </span>
              )}
            </span>
            <span className="max-w-full truncate">{u.username}</span>
          </li>
        ))}
      </ul>
      {view.remainingMs === 0 ? (
        <p className="text-center text-ink-soft">Süre doldu, adım kapanıyor.</p>
      ) : (
        <Button onClick={() => act('edit', { step: view.step })}>Düzenle</Button>
      )}
    </div>
  )
}
