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
  return (
    <>
      {screenFor(view)}
      <Suspense view={view} meId={user?.id} />
      <ResultFlash view={view} meId={user?.id} />
      {view.stage !== 'setup' && <Chat chat={view.chat} players={room.players.map((p) => p.user)} meId={user?.id} />}
    </>
  )
}

function screenFor(view: BkView) {
  switch (view.stage) {
    case 'setup':
      return <BkSetup view={view} />
    case 'playing':
      return <BkTable view={view} />
    case 'handOver':
      return <BkHandOver view={view} />
    default:
      return <BkFinished view={view} />
  }
}
