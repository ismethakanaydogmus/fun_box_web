import type { RoomView } from '../../lib/types'
import { MuhtemelResult } from './MuhtemelResult'
import { MuhtemelSetup } from './MuhtemelSetup'
import { MuhtemelVoting } from './MuhtemelVoting'
import type { MuhtemelView } from './types'

/** Picks the Kim Daha Muhtemel screen for the game's stage. */
export function Muhtemel({ room }: { room: RoomView }) {
  const view = room.game as MuhtemelView | null
  if (!view) return null
  switch (view.stage) {
    case 'setup':
      return <MuhtemelSetup view={view} connected={room.players.filter((p) => p.connected).length} />
    case 'voting':
      return <MuhtemelVoting view={view} />
    default:
      return <MuhtemelResult view={view} />
  }
}
