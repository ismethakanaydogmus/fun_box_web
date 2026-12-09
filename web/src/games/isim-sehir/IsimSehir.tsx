import type { RoomView } from '../../lib/types'
import { IsimSehirResult } from './IsimSehirResult'
import { IsimSehirScoring } from './IsimSehirScoring'
import { IsimSehirSetup } from './IsimSehirSetup'
import { IsimSehirWriting } from './IsimSehirWriting'
import type { IsimSehirView } from './types'

/** Picks the İsim Şehir screen for the game's stage. */
export function IsimSehir({ room }: { room: RoomView }) {
  const view = room.game as IsimSehirView | null
  if (!view) return null
  switch (view.stage) {
    case 'setup':
      return <IsimSehirSetup view={view} />
    case 'writing':
      return <IsimSehirWriting view={view} />
    case 'scoring':
      return <IsimSehirScoring view={view} />
    default:
      return <IsimSehirResult view={view} />
  }
}
