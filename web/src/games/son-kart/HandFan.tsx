import { useState } from 'react'
import { cardLabel } from './cards'
import { CardFace } from './CardFace'
import type { Card } from './types'

/**
 * My cards in an overlapping row that slides sideways. On my turn the cards I may play stand a little higher and the
 * rest fade; the first tap lifts a card, the second plays it, so a stray tap never throws a card away.
 */
export function HandFan({
  cards,
  playable,
  myTurn,
  onPlay,
  'data-fly': fly,
}: {
  cards: Card[]
  playable: number[]
  myTurn: boolean
  onPlay: (card: Card) => void
  'data-fly'?: string
}) {
  const [picked, setPicked] = useState<number | null>(null)
  const can = new Set(playable)

  return (
    <div data-fly={fly} className="shrink-0 overflow-x-auto [scrollbar-width:none]">
      <ul aria-label="Elim" className="mx-auto flex w-max px-3 pt-6 pb-2">
        {cards.map((c) => {
          const ok = myTurn && can.has(c.id)
          const up = picked === c.id && ok
          return (
            <li key={c.id} className="-ml-4 first:ml-0">
              <button
                type="button"
                aria-label={cardLabel(c)}
                aria-pressed={up}
                disabled={!ok}
                onClick={() => (up ? onPlay(c) : setPicked(c.id))}
                className={`block rounded-lg transition-transform duration-150 ease-out motion-reduce:transition-none ${
                  up ? '-translate-y-5' : ok ? '-translate-y-2' : ''
                }`}
              >
                <CardFace card={c} dim={myTurn && !ok} />
              </button>
            </li>
          )
        })}
      </ul>
    </div>
  )
}
