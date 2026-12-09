import { useRealtime } from '../../lib/realtime'
import { Button } from '../../ui/Button'
import { useToast } from '../../ui/Toast'
import { useGameAction } from '../useGameAction'
import type { IsimSehirView } from './types'

/** After each round: this round's points and the standings. After the last: the winner(s). */
export function IsimSehirResult({ view }: { view: IsimSehirView }) {
  const act = useGameAction()
  const { invoke } = useRealtime()
  const toast = useToast()
  const finished = view.stage === 'finished'
  const ranked = [...view.players].sort((a, b) => b.total - a.total)
  const name = (id: string) => view.players.find((p) => p.user.id === id)?.user.username ?? ''
  const winners = view.winners.map(name)
  const title = !finished
    ? `Tur ${view.round} bitti`
    : winners.length === 1
      ? `${winners[0]} kazandı!`
      : `Berabere: ${winners.slice(0, -1).join(', ')} ve ${winners[winners.length - 1]}`
  const last = view.round >= view.settings.rounds

  async function toLobby() {
    const result = await invoke<string>('EndGame').catch((e: Error) => e.message)
    if (result !== 'ok') toast(result, 'error')
  }

  return (
    <div className="flex flex-col gap-5 pb-4">
      <h2 className={`text-center font-display text-3xl font-black ${finished ? 'deal-in text-4xl' : ''}`}>{title}</h2>

      <ol aria-label="Sıralama" className="flex flex-col gap-2">
        {ranked.map((p, i) => {
          const won = finished && view.winners.includes(p.user.id)
          return (
            <li key={p.user.id} className={`piece flex items-center gap-3 p-3 ${won ? 'bg-mustard' : 'bg-card'}`}>
              <span className="w-6 text-center font-display text-xl font-black">{i + 1}</span>
              <span className="min-w-0 flex-1 truncate font-semibold">{p.user.username}</span>
              {!finished && <span className="text-sm font-semibold text-felt tabular-nums">+{p.roundPoints}</span>}
              <span className="w-12 text-right font-display text-2xl font-black tabular-nums">{p.total}</span>
            </li>
          )
        })}
      </ol>

      {finished ? (
        view.isHost ? (
          <Button variant="primary" onClick={toLobby}>
            Lobiye dön
          </Button>
        ) : (
          <p className="text-center text-sm text-ink-soft">Oda sahibi lobiye dönünce yeni oyun seçilir.</p>
        )
      ) : view.isHost ? (
        <Button variant="primary" onClick={() => act('next')}>
          {last ? 'Sonuçları gör' : 'Sonraki tur'}
        </Button>
      ) : (
        <p className="text-center text-sm text-ink-soft">Oda sahibi sonraki turu başlatacak.</p>
      )}
    </div>
  )
}
