import { useRef, useState } from 'react'
import { Button } from '../../ui/Button'
import { useGameAction } from '../useGameAction'
import { useWakeLock } from '../useWakeLock'
import { Revealed, Standings } from './parts'
import type { SonKartView } from './types'

/** Between hands: who went out, everyone's cards turned over, the totals; the host deals the next hand. */
export function SonKartHandOver({ view }: { view: SonKartView }) {
  const act = useGameAction()
  const [busy, setBusy] = useState(false)
  const sent = useRef(false)
  useWakeLock(true)
  const result = view.result
  const winner = result && view.seats.find((s) => s.user.id === result.winner)?.user.username

  async function next() {
    if (sent.current) return
    sent.current = true
    setBusy(true)
    const ok = await act('next', { hand: view.handNo })
    if (!ok) {
      sent.current = false
      setBusy(false)
    }
  }

  return (
    <div className="flex flex-col gap-5 pb-4">
      <p className="text-center text-sm text-ink-soft">
        {view.handNo}. el bitti, hedef {view.settings.target} puan
      </p>
      {result && (
        <h2 className="deal-in text-center font-display text-3xl font-black text-balance">
          {`${winner} eli bitirdi, +${result.points}`}
        </h2>
      )}
      {result && <Revealed result={result} seats={view.seats} />}
      <Standings seats={view.seats} />
      {view.isHost ? (
        <Button variant="primary" disabled={busy} className="sticky bottom-[max(1rem,env(safe-area-inset-bottom))]" onClick={next}>
          Sonraki el
        </Button>
      ) : (
        <p className="text-center text-sm text-ink-soft">Oda sahibi sonraki eli başlatacak.</p>
      )}
    </div>
  )
}
