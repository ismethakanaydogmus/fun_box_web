import { PALETTE, SIZE, WIDTHS } from './drawing'
import type { Op } from './types'

type Rgba = [number, number, number, number]
interface Img {
  data: Uint8ClampedArray
  width: number
  height: number
}

const rgba = (hex: string): Rgba => [parseInt(hex.slice(1, 3), 16), parseInt(hex.slice(3, 5), 16), parseInt(hex.slice(5, 7), 16), 255]

/** Draws `ops` from scratch on an 800×800 context; with `progress` below 1, only that share of it. */
export function renderOps(ctx: CanvasRenderingContext2D, ops: Op[], progress = 1) {
  replayer(ctx, ops)(progress)
}

/** One stroke; a single point is a dot. */
export function stroke(ctx: CanvasRenderingContext2D, c: number, w: number, p: number[]) {
  if (p.length < 2) return
  const width = WIDTHS[w]
  ctx.fillStyle = ctx.strokeStyle = PALETTE[c]
  if (p.length === 2 || (p.length === 4 && p[0] === p[2] && p[1] === p[3])) {
    ctx.beginPath()
    ctx.arc(p[0], p[1], width / 2, 0, Math.PI * 2)
    ctx.fill()
    return
  }
  ctx.lineWidth = width
  ctx.lineCap = 'round'
  ctx.lineJoin = 'round'
  ctx.beginPath()
  ctx.moveTo(p[0], p[1])
  // Smooth through the midpoints so fast strokes don't look jagged.
  for (let i = 2; i < p.length - 2; i += 2) ctx.quadraticCurveTo(p[i], p[i + 1], (p[i] + p[i + 2]) / 2, (p[i + 1] + p[i + 3]) / 2)
  ctx.lineTo(p[p.length - 2], p[p.length - 1])
  ctx.stroke()
}

/**
 * Paint-bucket fill: every pixel connected to (x, y) whose colour is within `tolerance` of the one there takes
 * `color`, then the filled area grows by one pixel so no pale seam is left along anti-aliased edges.
 */
export function floodFill(img: Img, x: number, y: number, color: Rgba, tolerance = 48) {
  const { data, width, height } = img
  x = Math.floor(x)
  y = Math.floor(y)
  // The canvas takes 0..800 inclusive; the last pixel is 799.
  if (x === width) x--
  if (y === height) y--
  if (x < 0 || y < 0 || x >= width || y >= height) return
  const start = (y * width + x) * 4
  const target = [data[start], data[start + 1], data[start + 2], data[start + 3]]
  if (target.every((v, i) => v === color[i])) return

  const near = (p: number) =>
    Math.abs(data[p] - target[0]) <= tolerance &&
    Math.abs(data[p + 1] - target[1]) <= tolerance &&
    Math.abs(data[p + 2] - target[2]) <= tolerance &&
    Math.abs(data[p + 3] - target[3]) <= tolerance
  const filled = new Uint8Array(width * height)
  let minX = x, maxX = x, minY = y, maxY = y
  const stack: number[] = [x, y]
  while (stack.length) {
    const sy = stack.pop()!
    let sx = stack.pop()!
    // Walk left to the start of this run, then fill right, queuing the rows above and below.
    while (sx > 0 && !filled[sy * width + sx - 1] && near((sy * width + sx - 1) * 4)) sx--
    let up = false
    let down = false
    for (; sx < width; sx++) {
      const i = sy * width + sx
      if (filled[i] || !near(i * 4)) break
      filled[i] = 1
      if (sx < minX) minX = sx
      if (sx > maxX) maxX = sx
      if (sy < minY) minY = sy
      if (sy > maxY) maxY = sy
      if (sy > 0) {
        const a = !filled[i - width] && near((i - width) * 4)
        if (a && !up) stack.push(sx, sy - 1)
        up = a
      }
      if (sy < height - 1) {
        const b = !filled[i + width] && near((i + width) * 4)
        if (b && !down) stack.push(sx, sy + 1)
        down = b
      }
    }
  }

  // Grow by one pixel, looking only around what was filled.
  for (let py = Math.max(0, minY - 1); py <= Math.min(height - 1, maxY + 1); py++)
    for (let px = Math.max(0, minX - 1); px <= Math.min(width - 1, maxX + 1); px++) {
      const i = py * width + px
      const grow =
        filled[i] ||
        (px > 0 && filled[i - 1] === 1) ||
        (px < width - 1 && filled[i + 1] === 1) ||
        (py > 0 && filled[i - width] === 1) ||
        (py < height - 1 && filled[i + width] === 1)
      if (grow) data.set(color, i * 4)
    }
}

const cost = (op: Op) => (op.t === 's' ? op.p.length / 2 : 1)

/**
 * Plays a drawing back on `ctx` in the order it was drawn: call the result with a progress from 0 to 1, as often as
 * you like. Finished ops are drawn once; only the stroke in progress is drawn again each time.
 */
export function replayer(ctx: CanvasRenderingContext2D, ops: Op[]) {
  ctx.fillStyle = '#ffffff'
  ctx.fillRect(0, 0, SIZE, SIZE)
  const total = ops.reduce((n, op) => n + cost(op), 0)
  let next = 0
  let spent = 0
  return (progress: number) => {
    const budget = progress >= 1 ? Infinity : Math.floor(total * progress)
    while (next < ops.length && spent + cost(ops[next]) <= budget) {
      drawOp(ctx, ops[next])
      spent += cost(ops[next])
      next++
    }
    const op = ops[next]
    if (op?.t === 's' && budget > spent) stroke(ctx, op.c, op.w, op.p.slice(0, (budget - spent) * 2))
  }
}

/** Draws one op on top of what is already there. */
export function drawOp(ctx: CanvasRenderingContext2D, op: Op) {
  if (op.t === 'c') {
    ctx.fillStyle = '#ffffff'
    ctx.fillRect(0, 0, SIZE, SIZE)
  } else if (op.t === 'f') {
    const img = ctx.getImageData(0, 0, SIZE, SIZE)
    floodFill(img, op.x, op.y, rgba(PALETTE[op.c]))
    ctx.putImageData(img, 0, 0)
  } else stroke(ctx, op.c, op.w, op.p)
}
