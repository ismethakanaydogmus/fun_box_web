/** Under each card: its name, then the shelf's lip and a little air (px). */
export const LABEL = 13
export const LEDGE = 8
export const SHELF_GAP = 4
/** Between cards on a shelf (px). */
export const CARD_GAP = 4
/** A card is 6 wide by 7 tall, like the avatars. */
export const faceHeight = (card: number) => Math.round((card * 7) / 6)
/** Smaller than this and the faces stop being readable; a tiny screen scrolls instead. */
const MIN_CARD = 30

/** Below this the shelves close up (thinner lip, almost no gap) before the faces shrink any further. */
const COMFORT_CARD = 34
const TIGHT = { ledge: 6, gap: 1 }

export type Stand = { cols: number; rows: number; card: number; ledge: number; gap: number }

/**
 * How to stand `n` people on shelves in a `width` × `height` box: the shelf width (3–8 cards) that gives the
 * biggest cards, so the whole board fits without scrolling. On a tie, fewer shelves. When even that leaves the
 * faces small, the shelves move closer together to win back a few pixels.
 */
export function standLayout(n: number, width: number, height: number): Stand {
  const roomy = fit(n, width, height, LEDGE, SHELF_GAP)
  if (roomy.card >= COMFORT_CARD) return roomy
  const tight = fit(n, width, height, TIGHT.ledge, TIGHT.gap)
  return tight.card > roomy.card ? tight : roomy
}

function fit(n: number, width: number, height: number, ledge: number, gap: number): Stand {
  let best: Stand = { cols: 8, rows: Math.ceil(n / 8), card: 0, ledge, gap }
  for (let cols = 3; cols <= 8; cols++) {
    const rows = Math.ceil(n / cols)
    const byWidth = (width - (cols - 1) * CARD_GAP) / cols
    const byHeight = ((height / rows - LABEL - ledge - gap) * 6) / 7
    let card = Math.floor(Math.min(byWidth, byHeight))
    // faceHeight rounds, which can add a pixel per shelf: step down until the shelves really fit.
    while (card > MIN_CARD && rows * (faceHeight(card) + LABEL + ledge + gap) > height) card--
    if (card >= best.card) best = { cols, rows, card, ledge, gap }
  }
  return { ...best, card: Math.max(MIN_CARD, best.card) }
}

/** Fills the shelves from the top, `cols` to a shelf. */
export function tiers<T>(items: T[], cols: number): T[][] {
  const out: T[][] = []
  for (let i = 0; i < items.length; i += cols) out.push(items.slice(i, i + cols))
  return out
}
