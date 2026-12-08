import type { TicketDto } from './types'

/**
 * A printed tombala card: 3 rows × 9 columns, empty cells hatched.
 * With `onToggle`, drawn numbers become buttons you tap to put a counter on (or take it off).
 */
export function TicketGrid({
  ticket,
  drawn,
  marked = [],
  onToggle,
  highlightRows = [],
}: {
  ticket: TicketDto
  drawn?: number[]
  marked?: number[]
  onToggle?: (n: number) => void
  highlightRows?: number[]
}) {
  const drawnSet = new Set(drawn)
  const markedSet = new Set(marked)
  return (
    <div role="grid" aria-label="Tombala kartı" className="piece overflow-hidden bg-card p-1.5">
      {ticket.rows.map((row, r) => (
        <div
          role="row"
          key={r}
          className={`grid grid-cols-9 ${r > 0 ? 'border-t-2 border-ink' : ''} ${highlightRows.includes(r) ? 'bg-mustard/40' : ''}`}
        >
          {row.map((n, c) => (
            <div
              role="gridcell"
              key={c}
              className={`grid aspect-square min-h-9 place-items-center ${c > 0 ? 'border-l-2 border-ink' : ''}`}
              style={n === 0 ? { background: 'repeating-linear-gradient(135deg, transparent 0 5px, rgb(184 67 47 / 0.18) 5px 7px)' } : undefined}
            >
              {n !== 0 && <Cell n={n} marked={markedSet.has(n)} canMark={drawnSet.has(n)} onToggle={onToggle} />}
            </div>
          ))}
        </div>
      ))}
    </div>
  )
}

function Cell({ n, marked, canMark, onToggle }: { n: number; marked: boolean; canMark: boolean; onToggle?: (n: number) => void }) {
  const face = (
    <span
      className={`grid size-[85%] place-items-center rounded-full font-display text-lg font-bold tabular-nums transition-colors duration-150 ${
        marked ? 'bg-felt text-card' : ''
      }`}
    >
      {n}
    </span>
  )
  if (!onToggle) return face
  return (
    <button
      type="button"
      aria-pressed={marked}
      aria-label={String(n)}
      disabled={!canMark}
      onClick={() => onToggle(n)}
      className="grid size-full place-items-center disabled:cursor-default"
    >
      {face}
    </button>
  )
}
