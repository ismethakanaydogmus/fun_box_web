import { useRef } from 'react'
import { avatarName, avatarSrc } from './avatars'
import { CARD_GAP, faceHeight, LABEL, LEDGE, SHELF_GAP, standLayout, tiers } from './stand'
import { useBoxSize } from './useBoxSize'

/**
 * My board as a tiered stand: everyone on shelves, the cards sized so the whole stand fits the space it gets.
 * A tap lowers a person (the card folds forward onto its shelf and shows its back) or lifts them again. Every card
 * keeps its full place as its tap target, so a lowered one never hides behind another. While I am picking my guess
 * a tap picks instead, lowered people included.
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
  const box = useRef<HTMLDivElement>(null)
  const { width, height } = useBoxSize(box)
  const { cols, card } = standLayout(board.length, width, height)
  const face = faceHeight(card)
  const left = board.filter((id) => !down.has(id)).length

  return (
    <section aria-label="Tahtam" className="flex min-h-0 flex-1 flex-col gap-1">
      <p className="text-right text-xs font-semibold text-ink-soft">{`Kalan ${left}`}</p>
      <div ref={box} className="flex min-h-0 flex-1 flex-col justify-center overflow-y-auto">
        {tiers(board, cols).map((shelf, i) => (
          <div key={i} style={{ marginBottom: SHELF_GAP }}>
            <ul aria-label={`Raf ${i + 1}`} className="flex justify-center" style={{ gap: CARD_GAP }}>
              {shelf.map((id) => {
                const isDown = down.has(id)
                return (
                  <li key={id}>
                    <button
                      type="button"
                      aria-label={avatarName(id)}
                      aria-pressed={isDown}
                      onClick={() => (picking ? onPick?.(id) : onToggle(id))}
                      style={{ width: card, height: face + LABEL }}
                      className="flex flex-col items-center justify-end rounded-md outline-offset-2"
                    >
                      <span className="flex w-full flex-1 items-end justify-center [perspective:600px]">
                        {isDown ? (
                          <span
                            data-back
                            style={{ width: card, height: face }}
                            className="block origin-bottom rounded-md border-2 border-ink bg-felt bg-[repeating-linear-gradient(45deg,transparent_0_5px,rgb(244_236_220/0.18)_5px_7px)] [transform:rotateX(-58deg)] transition-transform duration-200 ease-out motion-reduce:transition-none"
                          />
                        ) : (
                          <img
                            src={avatarSrc(id)}
                            alt=""
                            draggable={false}
                            style={{ width: card, height: face }}
                            className={`block origin-bottom rounded-md border-2 border-ink bg-paper transition-transform duration-200 ease-out motion-reduce:transition-none ${
                              picking ? 'ring-2 ring-mustard ring-offset-1' : ''
                            }`}
                          />
                        )}
                      </span>
                      <span
                        className={`w-full truncate text-center text-[0.65rem] leading-[13px] font-semibold ${isDown ? 'text-ink-soft line-through' : ''}`}
                      >
                        {avatarName(id)}
                      </span>
                    </button>
                  </li>
                )
              })}
            </ul>
            {/* The shelf's lip the cards stand on. */}
            <div
              aria-hidden
              style={{ height: LEDGE }}
              className="mx-auto rounded-sm border-2 border-ink bg-[#8a5530] shadow-[0_3px_0_rgb(42_33_24/0.35)]"
            />
          </div>
        ))}
      </div>
    </section>
  )
}
