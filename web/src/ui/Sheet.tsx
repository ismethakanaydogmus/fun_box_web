import { useEffect, type ReactNode } from 'react'

/** Bottom sheet: slides a card up from the table edge. Closes on backdrop tap or Escape. */
export function Sheet({ title, onClose, children }: { title: string; onClose: () => void; children: ReactNode }) {
  useEffect(() => {
    const onKey = (e: KeyboardEvent) => e.key === 'Escape' && onClose()
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [onClose])

  return (
    <div className="fixed inset-0 z-40 flex items-end justify-center bg-ink/40" onClick={onClose}>
      <div
        role="dialog"
        aria-modal="true"
        aria-label={title}
        onClick={(e) => e.stopPropagation()}
        className="piece deal-in mx-3 mb-3 flex max-h-[80dvh] w-full max-w-md flex-col gap-4 overflow-y-auto p-5"
      >
        <div className="flex items-center justify-between">
          <h2 className="text-xl font-bold">{title}</h2>
          <button onClick={onClose} aria-label="Kapat" className="grid h-10 w-10 place-items-center rounded-full text-2xl leading-none">
            ×
          </button>
        </div>
        {children}
      </div>
    </div>
  )
}
