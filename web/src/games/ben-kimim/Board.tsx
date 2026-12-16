import { avatarName } from './avatars'
import { Portrait } from './Portrait'

/**
 * My board: everyone in four columns. A tap lowers a person or lifts them again;
 * while I am picking my guess a tap picks instead, lowered people included.
 */
export function Board({
  board,
  down,
  onToggle,
  picking = false,
  onPick,
}: {
  board: string[]
  down: Set<string>
  onToggle: (id: string) => void
  picking?: boolean
  onPick?: (id: string) => void
}) {
  const left = board.filter((id) => !down.has(id)).length
  return (
    <section aria-label="Tahtam" className="flex flex-col gap-2">
      <p className="text-sm font-semibold text-ink-soft">{`Kalan ${left}`}</p>
      <ul className="grid grid-cols-4 gap-x-2 gap-y-3">
        {board.map((id) => (
          <li key={id} className="flex justify-center">
            <button
              type="button"
              aria-label={avatarName(id)}
              aria-pressed={down.has(id)}
              onClick={() => (picking ? onPick?.(id) : onToggle(id))}
              className={`press rounded-xl p-0.5 outline-offset-2 ${picking ? 'ring-2 ring-mustard' : ''}`}
            >
              <Portrait id={id} size={72} down={down.has(id)} />
            </button>
          </li>
        ))}
      </ul>
    </section>
  )
}
