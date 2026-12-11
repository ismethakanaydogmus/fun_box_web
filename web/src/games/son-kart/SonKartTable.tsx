import { useEffect, useRef, useState } from 'react'
import { useAuth } from '../../lib/auth'
import { Button } from '../../ui/Button'
import { useCountdown } from '../useCountdown'
import { useGameAction } from '../useGameAction'
import { useWakeLock } from '../useWakeLock'
import { CardFace } from './CardFace'
import { COLOR_HEX, isWild, PATTERNS } from './cards'
import { HandFan } from './HandFan'
import { Seats } from './Seats'
import { locative } from './turkish'
import { COLOR_NAMES, COLORS, HURRY_MS, type Card, type CardColor, type SonKartView } from './types'
import { useFlights } from './useFlights'
import { useScreenColumn } from './useScreenColumn'

/** A slight, steady tilt per card, so the discard pile looks thrown rather than stacked. */
const tilt = (id: number) => ((id * 37) % 13) - 6

/**
 * The table while a hand is on: seats on top, the piles in the middle framed in the color to match, a status line,
 * my cards and the action bar. The column is exactly as tall as the screen; only the strips slide sideways.
 */
export function SonKartTable({ view }: { view: SonKartView }) {
  const { user } = useAuth()
  const act = useGameAction()
  const left = useCountdown(view.remainingMs, view)
  const root = useRef<HTMLDivElement>(null)
  const height = useScreenColumn(root)
  const [picking, setPicking] = useState<{ turn: number; card: Card } | null>(null)
  useWakeLock(true)

  const myTurn = view.stage === 'playing' && view.isPlayer && !!user && view.turnUser === user.id
  const buzzed = useRef<number | null>(null)
  useEffect(() => {
    if (myTurn && buzzed.current !== view.turn) {
      buzzed.current = view.turn
      navigator.vibrate?.(40)
    }
  }, [myTurn, view.turn])

  useFlights(view.lastMove, root, user?.id)

  const at = { hand: view.handNo, turn: view.turn }
  // One answer per state: a quick second tap before the server replies would only earn an error toast.
  const sent = useRef<string | null>(null)
  const state = `${view.handNo}-${view.turn}-${view.drawn ?? ''}-${view.penalty}`
  function send(action: string, payload: object, key = state) {
    if (sent.current === key) return
    sent.current = key
    void act(action, payload).then((ok) => {
      if (!ok && sent.current === key) sent.current = null
    })
  }
  const me = user?.id
  const justCalled = view.lastMove?.kind === 'call' && view.lastMove.user === me
  const canCall = view.isPlayer && (view.catchable === me || (myTurn && view.hand.length === 2 && view.playable.length > 0 && !justCalled))
  const canCatch = view.isPlayer && view.catchable !== null && view.catchable !== me
  const owe = myTurn ? view.penalty : 0
  const turnName = view.seats.find((s) => s.user.id === view.turnUser)?.user.username
  const canDraw = myTurn && view.drawn === null
  const wildCard = picking?.turn === view.turn ? picking.card : null
  const hurry = left <= HURRY_MS

  function play(card: Card, color?: CardColor) {
    if (isWild(card) && !color) {
      setPicking({ turn: view.turn, card })
      return
    }
    setPicking(null)
    send('play', color ? { ...at, card: card.id, color } : { ...at, card: card.id })
  }
  const draw = () => send('draw', at)
  const thrown = view.lastMove?.kind === 'play' && (view.lastMove.card?.kind === 'arti2' || view.lastMove.card?.kind === 'arti4') ? view.lastMove : null
  const thrower = thrown && view.seats.find((s) => s.user.id === thrown.user)?.user.username
  const aktar = view.settings.stacking && view.playable.length > 0 ? ' ya da aktar' : ''

  return (
    <div ref={root} className="flex flex-col gap-2" style={{ height }}>
      <Seats seats={view.seats} turnUser={view.turnUser} direction={view.direction} remainingMs={left} meId={user?.id} />

      <div
        className="relative flex min-h-0 flex-1 flex-col items-center justify-center gap-3 rounded-[1.25rem] border-4 bg-felt/10 p-3"
        style={{ borderColor: view.color ? COLOR_HEX[view.color] : undefined }}
      >
        <div className="flex items-center justify-center gap-6">
          <button
            type="button"
            aria-label={canDraw ? `Kart çek, destede ${view.drawPile} kart` : `Çekme destesi, ${view.drawPile} kart`}
            disabled={!canDraw}
            onClick={draw}
            className="relative disabled:cursor-default"
          >
            <span aria-hidden className="absolute top-1 left-1">
              <CardFace card={{ id: -2, color: null, kind: 'renk', number: 0 }} faceDown />
            </span>
            <span data-fly="pile" className="relative block">
              <CardFace card={{ id: -1, color: null, kind: 'renk', number: 0 }} faceDown />
            </span>
            <span className="absolute -right-2 -bottom-2 min-w-7 rounded-full border-2 border-ink bg-card px-1 text-xs font-bold tabular-nums">
              {view.drawPile}
            </span>
          </button>

          <section aria-label="Ortadaki kart" className="relative grid place-items-center" style={{ width: 96, height: 132 }}>
            {[...view.under].reverse().map((c) => (
              <span key={c.id} aria-hidden className="absolute" style={{ transform: `rotate(${tilt(c.id) * 2}deg) translate(${tilt(c.id)}px, 2px)` }}>
                <CardFace card={c} />
              </span>
            ))}
            {view.top && (
              <span className="absolute" style={{ transform: `rotate(${tilt(view.top.id)}deg)` }}>
                <span data-fly="top" className="block">
                  <CardFace card={view.top} size="lg" />
                </span>
              </span>
            )}
          </section>
        </div>

        {view.penalty > 0 && (
          <span
            role="img"
            aria-label={`Birikmiş ceza +${view.penalty}`}
            className="absolute top-3 right-3 rotate-6 rounded-full border-2 border-ink bg-brick px-2.5 py-0.5 font-display text-xl font-black text-card"
          >
            +{view.penalty}
          </span>
        )}

        {view.color && (
          <p className="flex items-center gap-2 rounded-full border-2 border-ink bg-card px-3 py-0.5 text-sm font-semibold">
            <Swatch color={view.color} />
            Renk: {COLOR_NAMES[view.color]}
          </p>
        )}

        {wildCard && myTurn && (
          <div className="absolute inset-0 grid place-items-center rounded-[1rem] bg-paper/85 p-3">
            <div role="group" aria-label="Renk seç" className="piece flex w-full max-w-72 flex-col gap-3 p-4">
              <p className="font-display text-lg font-bold">Hangi renk olsun?</p>
              <div className="grid grid-cols-2 gap-2">
                {COLORS.map((c) => (
                  <button
                    key={c}
                    type="button"
                    onClick={() => play(wildCard, c)}
                    className="piece press flex min-h-14 items-center justify-center gap-2 font-semibold text-card"
                    style={{ backgroundColor: COLOR_HEX[c] }}
                  >
                    <Swatch color={c} />
                    {COLOR_NAMES[c]}
                  </button>
                ))}
              </div>
              <button type="button" onClick={() => setPicking(null)} className="text-sm text-ink-soft underline">
                Vazgeç
              </button>
            </div>
          </div>
        )}
      </div>

      <div className="flex shrink-0 items-center justify-between gap-3 px-1">
        <p className={`font-semibold ${myTurn ? 'text-felt' : ''}`}>{owe > 0
            ? thrower && thrown?.card
              ? `${thrower} ${thrown.card.kind === 'arti2' ? '+2' : '+4'} attı, ${owe} kart çekiyorsun${aktar}`
              : `+${owe} çekiyorsun${aktar}`
            : myTurn
              ? 'Sıra sende'
              : turnName
                ? `Sıra ${locative(turnName)}`
                : ''}</p>
        {view.stage === 'playing' && (
          <span role="timer" aria-label="Kalan süre" className={`font-bold tabular-nums ${hurry ? 'text-brick' : ''}`}>
            {Math.ceil(left / 1000)}
          </span>
        )}
      </div>

      {view.isPlayer && (
        <HandFan data-fly="hand" turn={`${view.handNo}-${view.turn}`} cards={view.hand} playable={view.playable} myTurn={myTurn} onPlay={play} />
      )}

      <div className="flex min-h-12 shrink-0 gap-2 pb-[max(0.25rem,env(safe-area-inset-bottom))]">
        {!view.isPlayer ? (
          <p className="m-auto text-sm text-ink-soft">İzliyorsun</p>
        ) : (
          <>
            {canCatch && (
              <Button
                className="flex-1 bg-brick! text-lg font-black text-card!"
                onClick={() => send('catch', { hand: view.handNo, target: view.catchable }, `catch-${view.lastMove?.seq}`)}
              >
                Yakala!
              </Button>
            )}
            {canCall && (
              <Button className="flex-1 bg-mustard! font-black" onClick={() => send('call', { hand: view.handNo }, `call-${view.lastMove?.seq}`)}>
                Son kart!
              </Button>
            )}
            {owe > 0 ? (
              <Button variant="primary" className="flex-1" onClick={draw}>
                +{owe} çek
              </Button>
            ) : myTurn && view.drawn === null ? (
              <Button variant="primary" className="flex-1" onClick={draw}>
                Kart çek
              </Button>
            ) : myTurn ? (
              <Button className="flex-1" onClick={() => send('pass', at)}>
                Pas
              </Button>
            ) : null}
          </>
        )}
      </div>
    </div>
  )
}

/** A small round chip in the color, with the color's own pattern so it is not told apart by hue alone. */
function Swatch({ color }: { color: CardColor }) {
  return (
    <svg aria-hidden viewBox="0 0 16 16" className="size-4 shrink-0">
      <circle cx="8" cy="8" r="7" fill={COLOR_HEX[color]} stroke="#2a2118" strokeWidth="1.5" />
      <text x="8" y="11.5" textAnchor="middle" fontSize="9" fill="#fffaf0">
        {{ cizgi: '/', nokta: '•', dalga: '~', kare: '▪' }[PATTERNS[color]]}
      </text>
    </svg>
  )
}
