import type { Op } from './types'

/** The canvas is always SIZE×SIZE logical pixels, whatever its size on screen. */
export const SIZE = 800

/** Index 0 is ink and 1 is white (the eraser); the server only knows the indexes. */
export const PALETTE = [
  '#2a2118', '#ffffff', '#8a8178', '#cfc6b8', '#b8432f', '#e2453c',
  '#ef8a2b', '#d9a441', '#f5d33f', '#5f6b2d', '#3fa34d', '#1f5c45',
  '#5bb8e8', '#2d5f7a', '#6d3b5e', '#f08cb5', '#f2c29b', '#8a5a35',
]
export const WHITE = 1
export const WIDTHS = [4, 10, 22, 44]

/** What the server takes (see CizGecirDrawing): a drawing past these is refused, so the pad stops first. */
export const MAX_OPS = 3000
export const MAX_POINTS = 60_000
export const MAX_BYTES = 256 * 1024

/** Drops every point closer than `min` to the last one kept; the first and last points always stay. */
export function simplify(points: number[], min = 2): number[] {
  if (points.length <= 4) return points
  const out = [points[0], points[1]]
  for (let i = 2; i < points.length - 2; i += 2) {
    const dx = points[i] - out[out.length - 2]
    const dy = points[i + 1] - out[out.length - 1]
    if (dx * dx + dy * dy >= min * min) out.push(points[i], points[i + 1])
  }
  out.push(points[points.length - 2], points[points.length - 1])
  return out
}

export interface Pad {
  ops: Op[]
  /** What undo took away, most recent last; any new op forgets it. */
  undone: Op[]
}

export type PadAction = { type: 'add'; op: Op } | { type: 'undo' } | { type: 'redo' } | { type: 'clear' }

export function padReducer(pad: Pad, a: PadAction): Pad {
  switch (a.type) {
    case 'add':
      return { ops: [...pad.ops, a.op], undone: [] }
    case 'clear':
      if (isBlank(pad.ops)) return pad
      // At the limit a clear op would be one too many: start over (it can't be undone then).
      return pad.ops.length >= MAX_OPS ? { ops: [], undone: [] } : { ops: [...pad.ops, { t: 'c' }], undone: [] }
    case 'undo':
      return pad.ops.length ? { ops: pad.ops.slice(0, -1), undone: [...pad.undone, pad.ops[pad.ops.length - 1]] } : pad
    case 'redo':
      return pad.undone.length ? { ops: [...pad.ops, pad.undone[pad.undone.length - 1]], undone: pad.undone.slice(0, -1) } : pad
  }
}

/** Nothing is on the canvas after its last clear. */
export function isBlank(ops: Op[]) {
  return ops.length === 0 || ops[ops.length - 1].t === 'c'
}

export function pointCount(ops: Op[]) {
  return ops.reduce((n, op) => n + (op.t === 's' ? op.p.length / 2 : 0), 0)
}

/** The reader asked their system for less motion. */
export const reducedMotion = () => window.matchMedia?.('(prefers-reduced-motion: reduce)').matches ?? false
