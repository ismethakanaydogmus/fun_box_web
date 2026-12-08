import type { RoomView } from '../../lib/types'
import { TombalaSetup } from './TombalaSetup'
import type { TombalaView } from './types'

/** Picks the Tombala screen for the game's stage. */
export function Tombala({ room }: { room: RoomView }) {
  const view = room.game as TombalaView | null
  if (!view) return null
  if (view.stage === 'setup') return <TombalaSetup view={view} />
  return <p className="text-ink-soft">Çekiliş sürüyor…</p>
}
