import { useRealtime } from '../../lib/realtime'
import { Avatar } from '../../ui/Avatar'
import { Button } from '../../ui/Button'
import { useToast } from '../../ui/Toast'
import { TicketGrid } from './TicketGrid'
import { STAGE_NAMES, type MarkedTicket, type Stage, type TombalaView } from './types'

const completedRows = (card: MarkedTicket) =>
  card.rows.flatMap((row, r) => (row.filter(Boolean).every((n) => card.marked.includes(n)) ? [r] : []))

/** Who won each stage, with the winning card. The host takes everyone back to the lobby. */
export function TombalaResults({ view }: { view: TombalaView }) {
  const { invoke } = useRealtime()
  const toast = useToast()
  const winners = view.drawing?.winners ?? []

  async function toLobby() {
    const result = await invoke<string>('EndGame').catch((e: Error) => e.message)
    if (result !== 'ok') toast(result, 'error')
  }

  return (
    <div className="flex flex-col gap-6">
      <h2 className="text-3xl font-bold">Oyun bitti</h2>
      {([1, 2, 3] as Stage[]).map((stage) => {
        const list = winners.filter((w) => w.stage === stage)
        return (
          <section key={stage} className="flex flex-col gap-3">
            <h3 className="text-xl font-bold">{STAGE_NAMES[stage]}</h3>
            {list.length === 0 && <p className="text-ink-soft">Kazanan çıkmadı.</p>}
            {list.map((w, i) => (
              <div key={i} className="deal-in flex flex-col gap-2">
                <div className="flex items-center gap-3">
                  <Avatar user={w.user} size={40} />
                  <span className="font-semibold">{w.user.username}</span>
                </div>
                <TicketGrid ticket={w.card} marked={w.card.marked} highlightRows={stage === 3 ? [] : completedRows(w.card)} />
              </div>
            ))}
          </section>
        )
      })}
      {view.isHost ? (
        <Button variant="primary" onClick={toLobby}>
          Lobiye dön
        </Button>
      ) : (
        <p className="text-center text-sm text-ink-soft">Oda sahibi lobiye dönünce yeni oyun seçilir.</p>
      )}
    </div>
  )
}
