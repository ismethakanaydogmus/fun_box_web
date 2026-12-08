import type { RoomView } from '../../lib/types'
import { TombalaPlay } from './TombalaPlay'
import { TombalaResults } from './TombalaResults'
import { TombalaSetup } from './TombalaSetup'
import type { TombalaView } from './types'

/** Picks the Tombala screen for the game's stage. */
export function Tombala({ room }: { room: RoomView }) {
  const view = room.game as TombalaView | null
  if (!view) return null
  if (room.phase === 'finished') return <TombalaResults view={view} />
  if (view.stage === 'setup') return <TombalaSetup view={view} />
  return <TombalaPlay view={view} />
}
