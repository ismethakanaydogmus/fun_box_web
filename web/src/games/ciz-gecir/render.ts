import { PALETTE, SIZE, WIDTHS } from './drawing'
import type { Op } from './types'

type Rgba = [number, number, number, number]
interface Img {
  data: Uint8ClampedArray
  width: number
  height: number
}

const rgba = (hex: string): Rgba => [parseInt(hex.slice(1, 3), 16), parseInt(hex.slice(3, 5), 16), parseInt(hex.slice(5, 7), 16), 255]

/**
 * Draws `ops` from scratch on an 800×800 context. With `progress` below 1 only that share of the points is drawn
 * (a stroke can stop halfway), which is how the album replays a drawing.
 */
export function renderOps(ctx: CanvasRenderingContext2D, ops: Op[], progress = 1) {
  ctx.globalCompositeOperation = 'source-over'
  ctx.fillStyle = '#ffffff'
  ctx.fillRect(0, 0, SIZE, SIZE)
  const total = ops.reduce((n, op) => n + (op.t === 's' ? op.p.length / 2 : 1), 0)
  let budget = progress >= 1 ? Infinity : Math.floor(total * progress)
  for (const op of ops) {
    if (budget <= 0) return
    if (op.t === 'c') {
      ctx.fillStyle = '#ffffff'
      ctx.fillRect(0, 0, SIZE, SIZE)
      budget--
    } else if (op.t === 'f') {
      const img = ctx.getImageData(0, 0, SIZE, SIZE)
      floodFill(img, op.x, op.y, rgba(PALETTE[op.c]))
      ctx.putImageData(img, 0, 0)
      budget--
    } else {
      const points = Math.min(op.p.length / 2, budget)
      stroke(ctx, op.c, op.w, op.p.slice(0, points * 2))
      budget -= points
    }
  }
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

  for (let py = 0; py < height; py++)
    for (let px = 0; px < width; px++) {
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
