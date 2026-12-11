import type { ReactNode, Ref } from 'react'
import type { UserDto } from '../../lib/types'
import { Avatar } from '../../ui/Avatar'
import { DrawingView } from './DrawingView'
import type { EntryView } from './types'

/** One step of an album: who made it, and the sentence (as a speech bubble) or the drawing. */
export function Entry({ entry, author, replay = false, ref, children }: { entry: EntryView; author: UserDto | undefined; replay?: boolean; ref?: Ref<HTMLLIElement>; children?: ReactNode }) {
  const name = author?.username ?? 'Biri'
  return (
    <li ref={ref} className="deal-in flex flex-col gap-1.5">
      <div className="flex items-center gap-2 text-sm">
        {author && <Avatar user={author} size={28} />}
        <span className="font-semibold">{name}</span>
        {entry.suggested && <span className="text-ink-soft">(öneri)</span>}
      </div>
      {entry.empty ? (
        <p className="rounded-[10px] border-2 border-dashed border-ink/40 px-4 py-3 text-ink-soft">Boş kaldı</p>
      ) : entry.kind === 'drawing' && entry.drawingId ? (
        <DrawingView id={entry.drawingId} label={`${name} çizdi`} replay={replay} />
      ) : (
        <p className="relative self-start rounded-2xl rounded-tl-sm border-2 border-ink bg-card px-4 py-2.5 font-display text-xl font-bold break-words">
          {entry.text}
        </p>
      )}
      {children}
    </li>
  )
}
