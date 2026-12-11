import { useEffect, useRef } from 'react'
import { Button } from '../../ui/Button'
import { useGameAction } from '../useGameAction'
import { reducedMotion } from './drawing'
import { Entry } from './Entry'
import { genitive } from './turkish'
import type { CizView } from './types'

/** The show: the host opens each album one step at a time, and everyone sees the same step at once. */
export function AlbumShow({ view }: { view: CizView }) {
  const act = useGameAction()
  const show = view.show!
  const user = (id: string) => view.players.find((p) => p.id === id)
  const newest = useRef<HTMLLIElement>(null)

  useEffect(() => {
    newest.current?.scrollIntoView?.({ behavior: reducedMotion() ? 'auto' : 'smooth', block: 'center' })
  }, [show.album, show.revealed])

  const more = show.revealed < show.total
  const label = more ? 'Sonraki' : show.album + 1 < show.albums ? 'Sonraki albüm' : 'Gösterimi bitir'
  const owner = user(show.owner)?.username ?? 'Birinin'

  return (
    <div className="flex flex-col gap-4 pb-4">
      <h2 className="text-2xl font-bold">{`${genitive(owner)} albümü (${show.album + 1}/${show.albums})`}</h2>
      <ol key={show.album} aria-label="Albüm" className="flex flex-col gap-5">
        {show.entries.map((e, i) => (
          <Entry key={i} entry={e} author={user(e.author)} replay={i === show.entries.length - 1} ref={i === show.entries.length - 1 ? newest : undefined} />
        ))}
      </ol>
      <p className="text-center text-sm text-ink-soft tabular-nums">{`${show.revealed}/${show.total} adım`}</p>
      {view.isHost ? (
        <Button
          variant="primary"
          className="sticky bottom-[max(1rem,env(safe-area-inset-bottom))]"
          onClick={() => act('next', { album: show.album, revealed: show.revealed })}
        >
          {label}
        </Button>
      ) : (
        <p className="text-center text-ink-soft">Oda sahibi albümü açıyor.</p>
      )}
    </div>
  )
}
