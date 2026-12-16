import { useEffect, useRef, useState, type ReactNode } from 'react'
import { useAuth } from '../../lib/auth'
import { useGameAction } from '../useGameAction'
import { ActionBar } from './ActionBar'
import { Board } from './Board'
import { GuessConfirm } from './GuessConfirm'
import { Heads } from './Heads'
import { prime } from './sound'
import { locative } from './turkish'
import { TurnBar } from './TurnBar'
import type { BkView } from './types'
import { useFlips } from './useFlips'
import { useScreenFit } from './useScreenFit'
import { useTurnTitle } from './useTurnTitle'

/**
 * A hand in play, one screen tall: the turn strip on top, everyone's heads (with the chat button at the row's end),
 * my stand taking the space left, and what I can do now at the bottom.
 */
export function BkTable({ view, chat }: { view: BkView; chat?: ReactNode }) {
  const { user } = useAuth()
  const act = useGameAction()
  const meId = user?.id
  const mySeat = view.seats.find((s) => s.user.id === meId)
  const myTurn = view.stage === 'playing' && !!mySeat && view.turnUser === meId
  const canAct = myTurn && !view.guess
  const { down, toggle } = useFlips(view)
  const root = useRef<HTMLDivElement>(null)
  const height = useScreenFit(root)
  useTurnTitle(myTurn)

  const key = `${view.hand}-${view.turn}`
  // Picking and the chosen person belong to one turn; a new turn drops them.
  const [pick, setPick] = useState<{ key: string; chosen: string | null } | null>(null)
  const picking = canAct && pick?.key === key
  const chosen = picking ? pick.chosen : null

  // One answer per turn: a quick second tap before the server replies would only earn an error toast.
  const sent = useRef<string | null>(null)
  function send(action: string, payload: object) {
    if (sent.current === key) return
    sent.current = key
    void act(action, { hand: view.hand, turn: view.turn, ...payload }).then((ok) => {
      if (!ok && sent.current === key) sent.current = null
    })
  }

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
  else if (mySeat.status === 'left') status = 'Bu elden çıktın. Sonraki elde yine oynarsın.'
  else if (!myTurn && turnName) status = `Sıra ${locative(turnName)}. Sorusunu cevaplayın.`

  return (
    <div ref={root} data-table className="flex flex-col gap-2" style={{ height }}>
      <TurnBar view={view} meId={meId} />
      <div className="flex items-center gap-2">
        <Heads seats={view.seats} turnUser={view.turnUser} meId={meId} />
        {chat}
      </div>
      {mySeat && (
        <Board
          board={view.board}
          down={down}
          onToggle={toggle}
          picking={picking}
          onPick={(id) => {
            prime()
            setPick({ key, chosen: id })
          }}
        />
      )}
      {!mySeat && <div className="flex-1" />}
      {(status || canAct) && (
        <div className="shrink-0 pb-[env(safe-area-inset-bottom)]">
          {canAct ? (
            <ActionBar
              picking={picking}
              onSkip={() => send('skip', {})}
              onGuess={() => {
                prime()
                setPick({ key, chosen: null })
              }}
              onCancel={() => setPick(null)}
            />
          ) : (
            <p className="rounded-2xl border-2 border-ink bg-card px-4 py-2.5 text-center leading-snug font-semibold">{status}</p>
          )}
        </div>
      )}
      {chosen && (
        <GuessConfirm
          avatar={chosen}
          onCancel={() => setPick({ key, chosen: null })}
          onConfirm={() => {
            prime()
            send('guess', { avatar: chosen })
          }}
        />
      )}
    </div>
  )
}
