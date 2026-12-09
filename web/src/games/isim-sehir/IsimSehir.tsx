import type { RoomView } from '../../lib/types'
import { IsimSehirSetup } from './IsimSehirSetup'
import { IsimSehirWriting } from './IsimSehirWriting'
import type { IsimSehirView } from './types'

/** Picks the İsim Şehir screen for the game's stage. */
export function IsimSehir({ room }: { room: RoomView }) {
  const view = room.game as IsimSehirView | null
  if (!view) return null
  if (view.stage === 'setup') return <IsimSehirSetup view={view} />
  if (view.stage === 'writing') return <IsimSehirWriting view={view} />
  return null
}
