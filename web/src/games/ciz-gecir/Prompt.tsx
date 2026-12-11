import type { ReactNode } from 'react'

/** A sentence someone wrote, set like a note passed along. */
export function Sentence({ children, big = false }: { children: ReactNode; big?: boolean }) {
  return (
    <blockquote className={`piece px-4 py-3 font-display font-bold break-words ${big ? 'text-2xl' : 'text-lg'}`}>{children}</blockquote>
  )
}

/** "Önceki adım boş kaldı" and similar: why the prompt is not what you might expect. */
export function Note({ children }: { children: ReactNode }) {
  return <p className="text-sm font-semibold text-brick">{children}</p>
}
