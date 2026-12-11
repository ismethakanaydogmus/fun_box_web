import { fireEvent, render, screen } from '@testing-library/react'
import { useEffect, useReducer, useRef } from 'react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { ToastProvider } from '../../ui/Toast'
import { padReducer } from './drawing'
import { DrawPad, type PendingStroke } from './DrawPad'
import type { Op } from './types'

const ctx = new Proxy({}, { get: () => () => ({ data: new Uint8ClampedArray(4) }) })
let seen: Op[] = []
let pending: PendingStroke = { current: null }

function Harness({ locked = false }: { locked?: boolean }) {
  const [pad, dispatch] = useReducer(padReducer, { ops: [], undone: [] })
  const ref = useRef<(() => Op | null) | null>(null)
  useEffect(() => {
    seen = pad.ops
    pending = ref
  })
  return <DrawPad pad={pad} dispatch={dispatch} tool="pen" color={0} width={1} label="Çizim alanı" locked={locked} pendingRef={ref} />
}

beforeEach(() => {
  vi.spyOn(HTMLCanvasElement.prototype, 'getContext').mockReturnValue(ctx as unknown as CanvasRenderingContext2D)
  vi.spyOn(HTMLCanvasElement.prototype, 'getBoundingClientRect').mockReturnValue({ left: 0, top: 0, width: 800, height: 800 } as DOMRect)
})
afterEach(() => vi.restoreAllMocks())

const pad = () => screen.getByRole('img', { name: 'Çizim alanı' })
const at = (x: number, y: number, extra: object = {}) => ({ pointerId: 1, pointerType: 'mouse', button: 0, clientX: x, clientY: y, ...extra })

function line() {
  fireEvent.pointerDown(pad(), at(10, 10))
  fireEvent.pointerMove(pad(), at(100, 100))
  fireEvent.pointerUp(pad(), at(100, 100))
}

const wrap = (ui: React.ReactNode) => <ToastProvider>{ui}</ToastProvider>

it('a mouse stroke becomes an op', () => {
  render(wrap(<Harness />))
  line()
  expect(seen).toEqual([{ t: 's', c: 0, w: 1, p: [10, 10, 100, 100] }])
})

it('a right click released outside the canvas does not block later strokes', () => {
  render(wrap(<Harness />))
  fireEvent.pointerDown(pad(), at(5, 5, { button: 2, pointerId: 7 }))
  line()
  expect(seen).toHaveLength(1)
})

it('hands over a stroke still being drawn, and draws nothing once locked', () => {
  const { rerender } = render(wrap(<Harness />))
  fireEvent.pointerDown(pad(), at(10, 10))
  fireEvent.pointerMove(pad(), at(50, 60))
  const stroke = { t: 's', c: 0, w: 1, p: [10, 10, 50, 60] }
  expect(pending.current?.()).toEqual(stroke)
  rerender(wrap(<Harness locked />))
  // Locked: the stroke in progress is frozen (not lost), and nothing new is drawn.
  fireEvent.pointerMove(pad(), at(400, 400))
  fireEvent.pointerUp(pad(), at(400, 400))
  expect(pending.current?.()).toEqual(stroke)
  line()
  expect(seen).toEqual([])
})
