import { useEffect, useState } from 'react'
import { useRealtime } from '../../lib/realtime'
import { Avatar } from '../../ui/Avatar'
import { Button } from '../../ui/Button'
import { useToast } from '../../ui/Toast'
import { Entry } from './Entry'
import { saveImage } from './saveImage'
import { genitive } from './turkish'
import type { CizView } from './types'
import { useAsset } from './useAsset'

function SaveButton({ id, name }: { id: string; name: string }) {
  const drawing = useAsset(id)
  const ready = drawing && drawing !== 'missing' ? drawing : null
  return (
    <button
      type="button"
      disabled={!ready}
      onClick={() => ready && void saveImage(ready.ops, name)}
      className="self-start text-sm font-semibold underline underline-offset-2 disabled:opacity-40"
    >
      Resmi kaydet
    </button>
  )
}

/** After the show: everyone leafs through any album on their own and can keep a drawing. */
export function CizFinished({ view }: { view: CizView }) {
  const { invoke } = useRealtime()
  const toast = useToast()
  const albums = view.albums ?? []
  const [open, setOpen] = useState(0)
  const user = (id: string) => view.players.find((p) => p.id === id)
  const album = albums[open]
  // The show leaves the page at the bottom of the last album; each album starts from the top.
  useEffect(() => {
    window.scrollTo?.({ top: 0 })
  }, [open])

  async function toLobby() {
    const r = await invoke<string>('EndGame').catch((e: Error) => e.message)
    if (r !== 'ok') toast(r, 'error')
  }

  return (
    <div className="flex flex-col gap-4 pb-4">
      <div role="group" aria-label="Albümler" className="-mx-1 flex gap-2 overflow-x-auto px-1 pb-1">
        {albums.map((a, i) => {
          const u = user(a.owner)
          return (
            <button
              key={a.owner}
              type="button"
              aria-pressed={open === i}
              onClick={() => setOpen(i)}
              className={`press flex shrink-0 items-center gap-1.5 rounded-full border-2 border-ink py-0.5 pr-3 pl-0.5 text-sm font-semibold ${open === i ? 'bg-ink text-card' : 'bg-card'}`}
            >
              {u && <Avatar user={u} size={28} />}
              {u?.username ?? '?'}
            </button>
          )
        })}
      </div>
      {album && (
        <>
          <h2 className="text-2xl font-bold">{`${genitive(user(album.owner)?.username ?? 'Birinin')} albümü`}</h2>
          <ol key={open} aria-label="Albüm" className="flex flex-col gap-5">
            {album.entries.map((e, i) => (
              <Entry key={i} entry={e} author={user(e.author)}>
                {e.kind === 'drawing' && e.drawingId && !e.empty && <SaveButton id={e.drawingId} name={`ciz-gecir-${i + 1}`} />}
              </Entry>
            ))}
          </ol>
        </>
      )}
      {view.isHost ? (
        <Button variant="primary" className="sticky bottom-[max(1rem,env(safe-area-inset-bottom))]" onClick={toLobby}>
          Lobiye dön
        </Button>
      ) : (
        <p className="text-center text-sm text-ink-soft">Oda sahibi lobiye dönünce yeni oyun seçilir.</p>
      )}
    </div>
  )
}
