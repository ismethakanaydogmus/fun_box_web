import { useEffect, useRef, type Dispatch, type PointerEvent, type RefObject } from 'react'
import { useToast } from '../../ui/Toast'
import { SIZE, WHITE, pointCount, simplify, type Pad, type PadAction } from './drawing'
import { drawOp, renderOps, stroke } from './render'
import type { Tool } from './Toolbar'
import type { Op } from './types'

/** What the server takes (see CizGecirDrawing): a drawing past these is refused, so the pad stops first. */
const MAX_OPS = 3000
const MAX_POINTS = 60_000
const MAX_BYTES = 256 * 1024

/** Lets the step read a stroke that is still being drawn, to send it when time runs out. */
export type PendingStroke = RefObject<(() => Op | null) | null>

/**
 * The square canvas you draw on with a finger or a mouse. Strokes become ops when the finger lifts; a second finger
 * cancels the stroke (so a pinch never draws). The page never scrolls or zooms from here.
 */
export function DrawPad({
  pad,
  dispatch,
  tool,
  color,
  width,
  label,
  locked = false,
  pendingRef,
}: {
  pad: Pad
  dispatch: Dispatch<PadAction>
  tool: Tool
  color: number
  width: number
  label: string
  /** Time is up: no more drawing; a stroke in progress is frozen and left to `pendingRef`. */
  locked?: boolean
  pendingRef?: PendingStroke
}) {
  const ref = useRef<HTMLCanvasElement>(null)
  const toast = useToast()
  /** The ops on the canvas right now, so one new op is drawn on top instead of redrawing everything. */
  const shown = useRef<Op[]>([])
  const live = useRef<{ id: number; points: number[]; before: ImageData } | null>(null)
  const fingers = useRef(new Set<number>())

  useEffect(() => {
    const ctx = ref.current?.getContext('2d', { willReadFrequently: true })
    if (!ctx) return
    const prev = shown.current
    const appended = pad.ops.length === prev.length + 1 && prev.every((op, i) => op === pad.ops[i])
    if (appended) drawOp(ctx, pad.ops[pad.ops.length - 1])
    else if (pad.ops !== prev) renderOps(ctx, pad.ops)
    shown.current = pad.ops
  }, [pad.ops])

  const at = (e: PointerEvent) => {
    const r = ref.current!.getBoundingClientRect()
    const clamp = (v: number) => Math.max(0, Math.min(SIZE, Math.round(v)))
    return [clamp(((e.clientX - r.left) / r.width) * SIZE), clamp(((e.clientY - r.top) / r.height) * SIZE)]
  }

  const liveOp = (): Op | null => {
    const s = live.current
    return s ? { t: 's', c: tool === 'eraser' ? WHITE : color, w: width, p: simplify(s.points) } : null
  }
  useEffect(() => {
    if (pendingRef) pendingRef.current = liveOp
  })

  const fits = (op: Op) => {
    const ops = [...pad.ops, op]
    const ok = ops.length <= MAX_OPS && pointCount(ops) <= MAX_POINTS && JSON.stringify({ ops }).length <= MAX_BYTES
    if (!ok) toast('Çizim sınırına ulaştın, daha fazla eklenemez.', 'error')
    return ok
  }

  const cancel = () => {
    const ctx = ref.current?.getContext('2d')
    if (live.current && ctx) ctx.putImageData(live.current.before, 0, 0)
    live.current = null
  }

  const down = (e: PointerEvent<HTMLCanvasElement>) => {
    // Only the main mouse button draws; other buttons are not tracked at all (their release may happen elsewhere).
    if (locked || (e.button !== 0 && e.pointerType === 'mouse')) return
    fingers.current.add(e.pointerId)
    if (fingers.current.size > 1) return cancel()
    const ctx = ref.current?.getContext('2d', { willReadFrequently: true })
    if (!ctx) return
    const [x, y] = at(e)
    if (tool === 'fill') {
      const op: Op = { t: 'f', c: color, x, y }
      if (fits(op)) dispatch({ type: 'add', op })
      return
    }
    ref.current!.setPointerCapture?.(e.pointerId)
    live.current = { id: e.pointerId, points: [x, y], before: ctx.getImageData(0, 0, SIZE, SIZE) }
    stroke(ctx, tool === 'eraser' ? WHITE : color, width, [x, y])
  }

  const move = (e: PointerEvent<HTMLCanvasElement>) => {
    const s = live.current
    // Once locked, a stroke in progress stays frozen as it is: the step sends it through `pendingRef`.
    if (!s || s.id !== e.pointerId || locked) return
    const ctx = ref.current?.getContext('2d')
    if (!ctx) return
    // Coalesced events keep fast strokes smooth on phones that batch them.
    const coalesced = e.nativeEvent.getCoalescedEvents?.()
    const events = coalesced?.length ? coalesced : [e.nativeEvent]
    for (const ev of events) {
      const [x, y] = at(ev as unknown as PointerEvent)
      const px = s.points[s.points.length - 2]
      const py = s.points[s.points.length - 1]
      if (x === px && y === py) continue
      s.points.push(x, y)
      stroke(ctx, tool === 'eraser' ? WHITE : color, width, [px, py, x, y])
    }
  }

  const up = (e: PointerEvent<HTMLCanvasElement>) => {
    fingers.current.delete(e.pointerId)
    const s = live.current
    if (!s || s.id !== e.pointerId || locked) return
    const op = liveOp()!
    live.current = null
    const ctx = ref.current?.getContext('2d')
    // Put back the canvas from before the stroke: the effect draws the finished, smoothed stroke on it.
    if (ctx) ctx.putImageData(s.before, 0, 0)
    if (fits(op)) dispatch({ type: 'add', op })
  }

  const lost = (e: PointerEvent<HTMLCanvasElement>) => {
    fingers.current.delete(e.pointerId)
    if (live.current?.id === e.pointerId) cancel()
  }

  return (
    <canvas
      ref={ref}
      role="img"
      aria-label={label}
      width={SIZE}
      height={SIZE}
      onPointerDown={down}
      onPointerMove={move}
      onPointerUp={up}
      onPointerCancel={lost}
      onLostPointerCapture={lost}
      onContextMenu={(e) => e.preventDefault()}
      style={{ touchAction: 'none' }}
      className={`block aspect-square w-full cursor-crosshair select-none rounded-[10px] border-[3px] border-ink bg-white ${tool === 'fill' ? 'cursor-cell' : ''}`}
    />
  )
}
