import { useRealtime } from '../../lib/realtime'
import { Button } from '../../ui/Button'
import { useToast } from '../../ui/Toast'
import { Standings } from './parts'
import type { BkView } from './types'
import { winnersOf } from './winners'

const andList = (names: string[]) =>
  names.length <= 1 ? (names[0] ?? '') : `${names.slice(0, -1).join(', ')} ve ${names[names.length - 1]}`

/** The end: the winner(s) and the ranking; the host takes everyone back to the lobby. */
export function BkFinished({ view }: { view: BkView }) {
  const { invoke } = useRealtime()
  const toast = useToast()
  const winners = winnersOf(view.seats)
  const name = (id: string) => view.seats.find((s) => s.user.id === id)?.user.username ?? ''
  const title =
    winners.length === 0 ? 'Oyun bitti' : winners.length === 1 ? `${name(winners[0])} kazandı!` : `Berabere: ${andList(winners.map(name))}`

  async function toLobby() {
    const r = await invoke<string>('EndGame').catch((e: Error) => e.message)
    if (r !== 'ok') toast(r, 'error')
  }

  return (
    <div className="flex flex-col gap-5 pb-4">
      <p className="text-center text-sm text-ink-soft">{`${view.hand} el oynandı`}</p>
      <h2 className="deal-in text-center font-display text-3xl font-black text-balance">{title}</h2>
      <Standings seats={view.seats} winners={winners} />
      {view.isHost ? (
        <Button variant="primary" className="sticky bottom-[max(1rem,env(safe-area-inset-bottom))]" onClick={toLobby}>
          Lobiye dön
        </Button>
      ) : (
        <p className="text-center text-sm text-ink-soft">Oda sahibi lobiye dönünce yeni oyun seçilir.</p>
      )}
    </div>
  )
}
