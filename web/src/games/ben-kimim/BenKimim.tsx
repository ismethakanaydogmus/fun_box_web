import type { ReactNode } from 'react'
import { useAuth } from '../../lib/auth'
import type { RoomView } from '../../lib/types'
import { useWakeLock } from '../useWakeLock'
import { BkFinished } from './BkFinished'
import { BkHandOver } from './BkHandOver'
import { BkSetup } from './BkSetup'
import { BkTable } from './BkTable'
import { Chat } from './Chat'
import { ResultFlash } from './ResultFlash'
import { Suspense } from './Suspense'
import type { BkView } from './types'

/** Picks the Ben Kimim screen for the game's stage; the guess moment, the result and the chat sit over every stage. */
export function BenKimim({ room }: { room: RoomView }) {
  const { user } = useAuth()
  useWakeLock(true)
  const view = room.game as BkView | null
  if (!view) return null
  const chat = <Chat chat={view.chat} players={room.players.map((p) => p.user)} meId={user?.id} room={room.code} />
  return (
    <>
      {screenFor(view, chat)}
      <Suspense view={view} meId={user?.id} />
      <ResultFlash view={view} meId={user?.id} />
    </>
  )
}

/** The chat button goes in the heads row while a hand is on, and above the screen between hands. */
function screenFor(view: BkView, chat: ReactNode) {
  switch (view.stage) {
    case 'setup':
      return <BkSetup view={view} />
    case 'playing':
      return <BkTable view={view} chat={chat} />
    default:
      return (
        <div className="flex flex-col gap-2">
          {view.chat && <div className="flex justify-end">{chat}</div>}
          {view.stage === 'handOver' ? <BkHandOver view={view} /> : <BkFinished view={view} />}
        </div>
      )
  }
}
