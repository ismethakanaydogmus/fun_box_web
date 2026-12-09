import type { RoomView } from '../../lib/types'
import { TabuSetup } from './TabuSetup'
import type { TabuView } from './types'

/** Picks the Tabu screen for the game's stage. */
export function Tabu({ room }: { room: RoomView }) {
  const view = room.game as TabuView | null
  if (!view) return null
  if (view.stage === 'setup') return <TabuSetup view={view} />
  return null
}
