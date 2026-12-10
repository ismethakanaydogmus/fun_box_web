import type { RoomView } from '../../lib/types'
import { KarisikSetup } from './KarisikSetup'
import type { KarisikView } from './types'

/** Picks the Karışık Kelimeler screen for the game's stage. */
export function Karisik({ room }: { room: RoomView }) {
  const view = room.game as KarisikView | null
  if (!view) return null
  switch (view.stage) {
    case 'setup':
      return <KarisikSetup view={view} connected={room.players.filter((p) => p.connected).length} />
    default:
      return null
  }
}
