import type { RoomView } from '../../lib/types'
import { Shout } from './Shout'
import { SonKartFinished } from './SonKartFinished'
import { SonKartHandOver } from './SonKartHandOver'
import { SonKartSetup } from './SonKartSetup'
import { SonKartTable } from './SonKartTable'
import type { SonKartView } from './types'

/** Picks the Son Kart screen for the game's stage. */
export function SonKart({ room }: { room: RoomView }) {
  const view = room.game as SonKartView | null
  if (!view) return null
  return (
    <>
      {screenFor(view)}
      <Shout view={view} />
    </>
  )
}

function screenFor(view: SonKartView) {
  switch (view.stage) {
    case 'setup':
      return <SonKartSetup view={view} />
    case 'playing':
      return <SonKartTable view={view} />
    case 'handOver':
      return <SonKartHandOver view={view} />
    default:
      return <SonKartFinished view={view} />
  }
}
