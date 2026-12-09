import { useRealtime } from '../../lib/realtime'
import { Button } from '../../ui/Button'
import { useToast } from '../../ui/Toast'
import { ScoreStrip, TurnSummaryCard } from './parts'
import type { TabuView } from './types'

/** The end: the winning team (or a draw), final scores, the last turn. The host takes everyone back to the lobby. */
export function TabuResults({ view }: { view: TabuView }) {
  const { invoke } = useRealtime()
  const toast = useToast()
  const winners = view.finished?.winners ?? []
  const title = winners.length === 1 ? `${view.teams[winners[0]]?.name} kazandı!` : 'Berabere!'

  async function toLobby() {
    const result = await invoke<string>('EndGame').catch((e: Error) => e.message)
    if (result !== 'ok') toast(result, 'error')
  }

  return (
    <div className="flex flex-col gap-5">
      <h2 className="deal-in text-center font-display text-4xl font-black">{title}</h2>
      <ScoreStrip teams={view.teams} active={winners.length === 1 ? winners[0] : undefined} />
      {view.finished?.last && <TurnSummaryCard summary={view.finished.last} teams={view.teams} />}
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
