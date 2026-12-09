import type { RoomView } from '../../lib/types'
import { TabuReady } from './TabuReady'
import { TabuResults } from './TabuResults'
import { TabuSetup } from './TabuSetup'
import { TabuTurn } from './TabuTurn'
import type { TabuView } from './types'

/** Picks the Tabu screen for the game's stage. */
export function Tabu({ room }: { room: RoomView }) {
  const view = room.game as TabuView | null
  if (!view) return null
  if (room.phase === 'finished' || view.stage === 'finished') return <TabuResults view={view} />
  if (view.stage === 'setup') return <TabuSetup view={view} />
  if (view.stage === 'turn' && view.turn) return <TabuTurn view={view} />
  if (view.ready) return <TabuReady view={view} />
  return null
}
