import { useEffect, useRef, useState } from 'react'
import { Button } from '../../ui/Button'
import { Sheet } from '../../ui/Sheet'
import { useToast } from '../../ui/Toast'
import { useCountdown } from '../useCountdown'
import { useGameAction } from '../useGameAction'
import { TicketGrid } from './TicketGrid'
import { claimLabel, STAGE_NAMES, type TombalaView } from './types'

const VIBRATE_KEY = 'funbox.tombala.vibrate'

/** Whether to vibrate on each new number: on unless this device turned it off. */
function useVibrateSetting(): [boolean, (on: boolean) => void] {
  const [on, setOn] = useState(() => {
    try {
      return localStorage.getItem(VIBRATE_KEY) !== 'off'
    } catch {
      return true
    }
  })
  const set = (next: boolean) => {
    setOn(next)
    try {
      localStorage.setItem(VIBRATE_KEY, next ? 'on' : 'off')
    } catch {
      // private mode: the choice lasts for this visit only
    }
  }
  return [on, set]
}

/** A round switch with a vibrating phone; crossed out when off. */
function VibrateToggle({ on, onChange }: { on: boolean; onChange: (on: boolean) => void }) {
  return (
    <button
      type="button"
      aria-label="Titreşim"
      aria-pressed={on}
      title={on ? 'Titreşim açık' : 'Titreşim kapalı'}
      onClick={() => onChange(!on)}
      className={`piece press grid size-11 shrink-0 place-items-center rounded-full ${on ? 'bg-felt text-card' : 'bg-card text-ink-soft'}`}
    >
      <svg viewBox="0 0 24 24" width="22" height="22" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" aria-hidden>
        <rect x="8" y="4" width="8" height="16" rx="2" />
        <path d="M4 9v6M20 9v6" />
        {!on && <path d="M3 3l18 18" />}
      </svg>
    </button>
  )
}

/** The drawing stage: last number, my cards to mark, the claim button, and the host's draw button. */
export function TombalaPlay({ view }: { view: TombalaView }) {
  const d = view.drawing!
  const act = useGameAction()
  const toast = useToast()
  const [showDrawn, setShowDrawn] = useState(false)
  const last = d.drawn.at(-1)
  const cooldown = useCountdown(d.drawCooldownMs, d)
  const blocked = useCountdown(d.drawBlockedMs, d)
  const [vibrate, setVibrate] = useVibrateSetting()

  // Only a number drawn while the screen is open buzzes, not the one already there when it opens.
  const shownLast = useRef(last)
  useEffect(() => {
    if (last === shownLast.current) return
    shownLast.current = last
    if (vibrate && last !== undefined) navigator.vibrate?.(40)
  }, [last, vibrate])

  function changeVibrate(on: boolean) {
    setVibrate(on)
    if (!on) return
    if ('vibrate' in navigator) navigator.vibrate(40)
    else toast('Bu telefonun tarayıcısı titreşimi desteklemiyor.', 'error')
  }

  const seenWinners = useRef(d.winners.length)
  useEffect(() => {
    d.winners.slice(seenWinners.current).forEach((w) => toast(`${w.user.username} ${STAGE_NAMES[w.stage]} yaptı!`))
    seenWinners.current = d.winners.length
  }, [d.winners, toast])

  // After Tombala, or once all 90 are out, the host's next press ends the game, under the same waits as a draw.
  const idle = d.tombalaWon || d.drawn.length === 90 ? 'Sonuçları göster' : 'Sayı çek'
  const drawLabel =
    blocked > 0
      ? `Çinko bekleniyor (${Math.ceil(blocked / 1000)})`
      : cooldown > 0
        ? `${idle} (${Math.ceil(cooldown / 1000)})`
        : idle

  return (
    <div className="flex flex-col gap-6">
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
          <div className="flex items-center gap-2">
            <Button className="min-h-10 px-3 text-sm" onClick={() => setShowDrawn(true)}>
              Çekilenler ({d.drawn.length})
            </Button>
            <VibrateToggle on={vibrate} onChange={changeVibrate} />
          </div>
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
    </div>
  )
}
