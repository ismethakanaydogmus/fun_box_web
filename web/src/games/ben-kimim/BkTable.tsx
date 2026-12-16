import { useEffect, useRef } from 'react'
import { useAuth } from '../../lib/auth'
import { Board } from './Board'
import { Heads } from './Heads'
import { locative } from './turkish'
import { TurnBar } from './TurnBar'
import type { BkView } from './types'
import { useFlips } from './useFlips'
import { useTurnTitle } from './useTurnTitle'

/** A hand in play: the turn strip on top, everyone's heads, my board and what I can do now at the bottom. */
export function BkTable({ view }: { view: BkView }) {
  const { user } = useAuth()
  const meId = user?.id
  const mySeat = view.seats.find((s) => s.user.id === meId)
  const myTurn = view.stage === 'playing' && !!mySeat && view.turnUser === meId
  const { down, toggle } = useFlips(view)
  useTurnTitle(myTurn)

  const buzzed = useRef<number | null>(null)
  useEffect(() => {
    if (myTurn && buzzed.current !== view.turn) {
      buzzed.current = view.turn
      navigator.vibrate?.([60, 60, 60])
    }
  }, [myTurn, view.turn])

  const turnName = view.seats.find((s) => s.user.id === view.turnUser)?.user.username
  let status: string | null = null
  if (!mySeat) status = 'İzliyorsun'
  else if (mySeat.status === 'found') status = `Buldun! +${mySeat.handPoints}`
  else if (mySeat.status === 'out') status = 'Elendin. Diğerlerinin sorularını cevaplamaya devam et.'
  else if (!myTurn && turnName) status = `Sıra ${locative(turnName)}. Sorusunu cevaplayın.`

  return (
    <div className="flex flex-col gap-2 pb-24">
      <TurnBar view={view} meId={meId} />
      <Heads seats={view.seats} turnUser={view.turnUser} meId={meId} />
      {mySeat && <Board board={view.board} down={down} onToggle={toggle} />}
      {status && (
        <div className="sticky bottom-[max(1rem,env(safe-area-inset-bottom))] z-10 rounded-2xl border-2 border-ink bg-card px-4 py-3 text-center font-semibold">
          {status}
        </div>
      )}
    </div>
  )
}
