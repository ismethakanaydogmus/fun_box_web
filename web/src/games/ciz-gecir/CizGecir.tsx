import { useEffect } from 'react'
import type { RoomView } from '../../lib/types'
import { useWakeLock } from '../useWakeLock'
import { AlbumShow } from './AlbumShow'
import { CizFinished } from './CizFinished'
import { CizSetup } from './CizSetup'
import { DrawStep } from './DrawStep'
import type { CizView } from './types'
import { WaitStep } from './WaitStep'
import { WriteStep } from './WriteStep'

/** Picks the Çiz Geçir screen for the game's stage. */
export function CizGecir({ room }: { room: RoomView }) {
  const view = room.game as CizView | null
  if (!view) return null
  return <Screen view={view} />
}

function Screen({ view }: { view: CizView }) {
  const playing = view.stage === 'playing'
  useWakeLock(playing || view.stage === 'album')

  // A short buzz when a new step starts, so a phone left on the table says it's time; a reload mid-step stays quiet.
  useEffect(() => {
    if (!playing || !view.isPlayer) return
    const key = `cizbuzz:${view.gameId}`
    try {
      if (sessionStorage.getItem(key) === String(view.step)) return
      sessionStorage.setItem(key, String(view.step))
    } catch {
      // No storage: buzz anyway.
    }
    navigator.vibrate?.(80)
  }, [playing, view.isPlayer, view.gameId, view.step])

  switch (view.stage) {
    case 'setup':
      return <CizSetup view={view} />
    case 'playing': {
      if (!view.isPlayer || !view.task)
        return (
          <div className="flex flex-col gap-2 py-8 text-center">
            <h2 className="text-2xl font-bold">Çiz Geçir</h2>
            <p className="text-ink-soft">Oyun sürüyor, albüm gösteriminde sen de izleyeceksin.</p>
            <p className="text-sm text-ink-soft tabular-nums">{`Adım ${view.step + 1}/${view.steps}`}</p>
          </div>
        )
      const key = `${view.gameId}:${view.step}`
      if (view.task.submitted) return <WaitStep key={key} view={view} />
      return view.task.kind === 'draw' ? <DrawStep key={key} view={view} /> : <WriteStep key={key} view={view} />
    }
    case 'album':
      return <AlbumShow view={view} />
    default:
      return <CizFinished view={view} />
  }
}
