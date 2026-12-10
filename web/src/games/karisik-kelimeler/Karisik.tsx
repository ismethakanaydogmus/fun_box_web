import type { RoomView } from '../../lib/types'
import { KarisikFinished } from './KarisikFinished'
import { KarisikRound } from './KarisikRound'
import { KarisikSetup } from './KarisikSetup'
import type { KarisikView } from './types'

/** Picks the Karışık Kelimeler screen for the game's stage. */
export function Karisik({ room }: { room: RoomView }) {
  const view = room.game as KarisikView | null
  if (!view) return null
  switch (view.stage) {
    case 'setup':
      return <KarisikSetup view={view} connected={room.players.filter((p) => p.connected).length} />
    case 'playing':
    case 'roundOver':
      return <KarisikRound view={view} />
    default:
      return <KarisikFinished view={view} />
  }
}
