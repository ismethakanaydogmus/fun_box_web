import { useRealtime } from '../../lib/realtime'
import { Button } from '../../ui/Button'
import { useToast } from '../../ui/Toast'
import { useWakeLock } from '../useWakeLock'
import { Standings } from './parts'
import type { KarisikView } from './types'

export const andList = (names: string[]) =>
  names.length <= 1 ? (names[0] ?? '') : `${names.slice(0, -1).join(', ')} ve ${names[names.length - 1]}`

/** After the last word: the winner(s) and everyone's total. */
export function KarisikFinished({ view }: { view: KarisikView }) {
  const { invoke } = useRealtime()
  const toast = useToast()
  useWakeLock(true)
  const name = (id: string) => view.players.find((p) => p.user.id === id)?.user.username ?? ''
  const title = view.winners.length === 1 ? `${name(view.winners[0])} kazandı!` : `Berabere: ${andList(view.winners.map(name))}`

  async function toLobby() {
    const r = await invoke<string>('EndGame').catch((e: Error) => e.message)
    if (r !== 'ok') toast(r, 'error')
  }

  return (
    <div className="flex flex-col gap-5 pb-4">
      <p className="text-center text-sm text-ink-soft">{view.settings.words} kelime bitti</p>
      <h2 className="deal-in text-center font-display text-3xl font-black text-balance">{title}</h2>
      <Standings players={view.players} winners={view.winners} />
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
