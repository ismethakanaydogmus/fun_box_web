import { useState } from 'react'
import { useAuth } from '../../lib/auth'
import { Avatar } from '../../ui/Avatar'
import { useCountdown } from '../useCountdown'
import { useGameAction } from '../useGameAction'
import { useWakeLock } from '../useWakeLock'
import type { MuhtemelView } from './types'

const HURRY_MS = 3000

/** The question on top, a thin countdown under it, and one big button per player to vote with. */
export function MuhtemelVoting({ view }: { view: MuhtemelView }) {
  const { user } = useAuth()
  const act = useGameAction()
  const left = useCountdown(view.remainingMs, view)
  // A tap shows at once; it stands until the server's vote changes (the echo, or another tab) or the round moves on.
  const [local, setLocal] = useState<{ server: string | null; round: number; target: string } | null>(null)
  const picked = local && local.server === view.myVote && local.round === view.round ? local.target : view.myVote
  useWakeLock(true)

  const total = view.settings.seconds * 1000
  const hurry = left <= HURRY_MS

  async function vote(target: string) {
    if (target === picked || left === 0) return
    setLocal({ server: view.myVote, round: view.round, target })
    navigator.vibrate?.(30)
    if (!(await act('vote', { round: view.round, target }))) setLocal(null)
  }

  return (
    <div className="flex flex-col gap-5 pb-4">
      <section className="piece flex flex-col gap-3 p-5">
        <p className="text-sm text-ink-soft">
          Soru {view.round}/{view.settings.questions}
        </p>
        <h2 className="text-center font-display text-[1.4rem] leading-snug font-bold text-balance">{view.question}</h2>
        <div className="flex items-center gap-3">
          <div className="h-2 flex-1 overflow-hidden rounded-full bg-paper">
            <div
              data-testid="countdown-bar"
              className={`h-full rounded-full transition-[width] duration-200 ease-linear ${hurry ? 'bg-brick' : 'bg-felt'}`}
              style={{ width: `${Math.min(100, (left / total) * 100)}%` }}
            />
          </div>
          <span aria-label="Kalan süre" className={`w-8 text-right font-bold tabular-nums ${hurry ? 'text-brick' : ''}`}>
            {Math.ceil(left / 1000)}
          </span>
        </div>
      </section>

      {view.isPlayer ? (
        <>
          <div className="grid grid-cols-2 gap-3">
            {view.players.map((p) => {
              const mine = p.user.id === user?.id
              const on = picked === p.user.id
              return (
                <button
                  key={p.user.id}
                  type="button"
                  aria-pressed={on}
                  disabled={left === 0}
                  aria-label={mine ? `${p.user.username} (sen)` : p.user.username}
                  onClick={() => vote(p.user.id)}
                  className={`piece press flex min-h-14 items-center gap-2 px-3 py-2 text-left font-semibold ${on ? 'bg-ink! text-card! disabled:opacity-100' : 'disabled:opacity-60'}`}
                >
                  <Avatar user={p.user} size={32} dim={!p.connected} />
                  <span className="flex min-w-0 flex-1 flex-col leading-tight">
                    <span className="truncate">{p.user.username}</span>
                    {mine && <span className={`text-xs font-normal ${on ? 'text-card' : 'text-ink-soft'}`}>Sen</span>}
                  </span>
                </button>
              )
            })}
          </div>
          <p className="text-center text-sm text-ink-soft">
            {view.voted.length}/{view.players.length} oy verdi
          </p>
        </>
      ) : (
        <p className="text-center text-ink-soft">Bu soruyu izliyorsun.</p>
      )}
    </div>
  )
}
