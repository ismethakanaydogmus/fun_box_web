import { useEffect, useRef, useState } from 'react'
import { useRealtime } from '../../lib/realtime'
import { Button } from '../../ui/Button'
import { Sheet } from '../../ui/Sheet'
import { useToast } from '../../ui/Toast'
import { useGameAction } from '../useGameAction'
import { TicketGrid } from './TicketGrid'
import { claimLabel, STAGE_NAMES, type TombalaView } from './types'

/**
 * Counts down locally from the server's remaining time. Restarts on every new state from the server (`stamp`),
 * not only when the number changes: two draws in a row both report 3000 ms.
 */
function useCountdown(ms: number, stamp: unknown) {
  const [left, setLeft] = useState(ms)
  useEffect(() => {
    const end = Date.now() + ms
    setLeft(ms)
    if (ms <= 0) return
    const id = setInterval(() => {
      const rest = Math.max(0, end - Date.now())
      setLeft(rest)
      if (rest === 0) clearInterval(id)
    }, 250)
    return () => clearInterval(id)
  }, [ms, stamp])
  return left
}

/** The drawing stage: last number, my cards to mark, the claim button, and the host's draw button. */
export function TombalaPlay({ view }: { view: TombalaView }) {
  const d = view.drawing!
  const act = useGameAction()
  const { invoke } = useRealtime()
  const toast = useToast()
  const [showDrawn, setShowDrawn] = useState(false)
  const [confirmEnd, setConfirmEnd] = useState(false)
  const last = d.drawn.at(-1)
  const cooldown = useCountdown(d.drawCooldownMs, d)
  const blocked = useCountdown(d.drawBlockedMs, d)

  useEffect(() => {
    if (last !== undefined) navigator.vibrate?.(40)
  }, [last])

  const seenWinners = useRef(d.winners.length)
  useEffect(() => {
    d.winners.slice(seenWinners.current).forEach((w) => toast(`${w.user.username} ${STAGE_NAMES[w.stage]} yaptı!`))
    seenWinners.current = d.winners.length
  }, [d.winners, toast])

  async function endGame() {
    setConfirmEnd(false)
    const result = await invoke<string>('EndGame').catch((e: Error) => e.message)
    if (result !== 'ok') toast(result, 'error')
  }

  // After Tombala the host's next press ends the game, under the same waits as a draw.
  const idle = d.tombalaWon ? 'Sonuçları göster' : 'Sayı çek'
  const drawLabel =
    blocked > 0
      ? `Çinko bekleniyor (${Math.ceil(blocked / 1000)})`
      : cooldown > 0
        ? `${idle} (${Math.ceil(cooldown / 1000)})`
        : idle

  return (
    <div className="flex flex-col gap-6 pb-24">
      <section className="flex items-center gap-5">
        <div
          aria-label="Son sayı"
          className="piece grid size-28 shrink-0 place-items-center rounded-full bg-mustard font-display text-5xl font-black tabular-nums"
        >
          <span key={last} className="deal-in">
            {last ?? '–'}
          </span>
        </div>
        <div className="flex flex-col items-start gap-2">
          <p className="text-ink-soft">{d.drawn.length === 0 ? 'Henüz sayı çekilmedi.' : `${d.drawn.length} sayı çekildi, ${90 - d.drawn.length} kaldı.`}</p>
          <Button className="min-h-10 px-3 text-sm" onClick={() => setShowDrawn(true)}>
            Çekilenler ({d.drawn.length})
          </Button>
        </div>
      </section>

      {view.isHost && (
        <Button variant="primary" disabled={blocked > 0 || cooldown > 0} onClick={() => act('draw')}>
          {drawLabel}
        </Button>
      )}

      {d.winners.length > 0 && (
        <ul className="flex flex-col gap-1 text-sm">
          {d.winners.map((w, i) => (
            <li key={i}>
              <span className="font-semibold">{STAGE_NAMES[w.stage]}:</span> {w.user.username}
            </li>
          ))}
        </ul>
      )}

      {d.participant ? (
        <ol className="flex flex-col gap-4">
          {d.myCards.map((card, i) => (
            <li key={i}>
              <TicketGrid
                ticket={card}
                drawn={d.drawn}
                marked={card.marked}
                onToggle={(n) => act(card.marked.includes(n) ? 'unmark' : 'mark', { card: i, number: n })}
              />
            </li>
          ))}
        </ol>
      ) : (
        <p className="text-ink-soft">Bu elde kartın yok, izliyorsun.</p>
      )}

      {view.isHost && (
        <button type="button" className="self-center text-sm text-ink-soft underline underline-offset-2" onClick={() => setConfirmEnd(true)}>
          Oyunu bitir
        </button>
      )}

      {d.claimable.length > 0 && (
        <div className="fixed inset-x-0 bottom-0 z-30 mx-auto max-w-md px-5 pb-4">
          <Button variant="danger" className="deal-in min-h-16 w-full text-2xl" onClick={() => act('claim')}>
            {claimLabel(d.claimable)}
          </Button>
        </div>
      )}

      {showDrawn && (
        <Sheet title="Çekilen sayılar" onClose={() => setShowDrawn(false)}>
          <div className="grid grid-cols-10 gap-1">
            {Array.from({ length: 90 }, (_, i) => i + 1).map((n) => (
              <span
                key={n}
                className={`grid aspect-square place-items-center rounded-full text-sm tabular-nums ${
                  d.drawn.includes(n) ? 'bg-felt font-bold text-card' : 'text-ink-soft'
                }`}
              >
                {n}
              </span>
            ))}
          </div>
        </Sheet>
      )}

      {confirmEnd && (
        <Sheet title="Oyunu bitir" onClose={() => setConfirmEnd(false)}>
          <p>Oyun herkes için biter ve lobiye dönülür.</p>
          <Button variant="danger" onClick={endGame}>
            Evet, bitir
          </Button>
        </Sheet>
      )}
    </div>
  )
}
