import { useRealtime } from '../../lib/realtime'
import { Button } from '../../ui/Button'
import { useToast } from '../../ui/Toast'
import { useWakeLock } from '../useWakeLock'
import { Revealed, Standings } from './parts'
import type { SonKartView } from './types'

const andList = (names: string[]) =>
  names.length <= 1 ? (names[0] ?? '') : `${names.slice(0, -1).join(', ')} ve ${names[names.length - 1]}`

/** The end: the winner(s), the ranking and the last hand's cards; the host takes everyone back to the lobby. */
export function SonKartFinished({ view }: { view: SonKartView }) {
  const { invoke } = useRealtime()
  const toast = useToast()
  useWakeLock(true)
  const name = (id: string) => view.seats.find((s) => s.user.id === id)?.user.username ?? ''
  const title =
    view.winners.length === 0
      ? 'Oyun bitti'
      : view.winners.length === 1
        ? `${name(view.winners[0])} kazandı!`
        : `Berabere: ${andList(view.winners.map(name))}`

  async function toLobby() {
    const r = await invoke<string>('EndGame').catch((e: Error) => e.message)
    if (r !== 'ok') toast(r, 'error')
  }

  return (
    <div className="flex flex-col gap-5 pb-4">
      <p className="text-center text-sm text-ink-soft">{view.settings.target === 0 ? 'Tek el bitti' : `${view.handNo} el oynandı`}</p>
      <h2 className="deal-in text-center font-display text-3xl font-black text-balance">{title}</h2>
      <Standings seats={view.seats} winners={view.winners} />
      {view.result && view.result.hands.some((h) => h.cards.length > 0) && (
        <section className="flex flex-col gap-2">
          <h3 className="font-semibold">Son elde kalan kartlar</h3>
          <Revealed result={view.result} seats={view.seats} />
        </section>
      )}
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
