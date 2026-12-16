import { avatarName, avatarSrc } from './avatars'

/**
 * One person as a little framed card with their name under it.
 * `hidden` is my own head: a "?" instead of the face. `down` tips the face back and greys it,
 * the name stays readable so it can be lifted again.
 */
export function Portrait({
  id,
  size,
  down = false,
  hidden = false,
  label,
}: {
  id: string | null
  size: number
  down?: boolean
  hidden?: boolean
  label?: string
}) {
  const face = { width: size, height: Math.round((size * 7) / 6) }
  return (
    <span data-down={down ? 'true' : undefined} className="flex flex-col items-center gap-1" style={{ width: size }}>
      <span className="[perspective:400px]">
        {hidden || !id ? (
          <span
            role="img"
            aria-label="Sen"
            style={{ ...face, fontSize: size * 0.5 }}
            className="flex items-center justify-center rounded-xl border-2 border-dashed border-ink bg-mustard/30 font-display font-bold text-ink"
          >
            ?
          </span>
        ) : (
          <img
            src={avatarSrc(id)}
            alt=""
            draggable={false}
            style={face}
            className={`block origin-bottom rounded-xl border-2 border-ink bg-paper transition-[transform,filter,opacity] duration-300 ease-out motion-reduce:transition-none ${
              down ? 'opacity-45 grayscale [transform:rotateX(58deg)]' : ''
            }`}
          />
        )}
      </span>
      <span className={`w-full truncate text-center text-xs leading-tight font-semibold ${down ? 'text-ink-soft line-through' : ''}`}>
        {label ?? (hidden || !id ? 'Sen' : avatarName(id))}
      </span>
    </span>
  )
}
