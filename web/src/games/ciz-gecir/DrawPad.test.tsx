import { fireEvent, render, screen } from '@testing-library/react'
import { useEffect, useReducer, useRef } from 'react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { ToastProvider } from '../../ui/Toast'
import { padReducer, type Pad } from './drawing'
import { DrawPad, type PendingStroke } from './DrawPad'
import type { Tool } from './Toolbar'
import type { Op } from './types'

let calls: string[] = []
const ctx = new Proxy({}, { get: (_, name) => (...args: unknown[]) => (calls.push(String(name)), { data: new Uint8ClampedArray(4), args }) })
let seen: Op[] = []
let pending: PendingStroke = { current: null }

function Harness({ locked = false, start = { ops: [], undone: [] }, tool = 'pen' }: { locked?: boolean; start?: Pad; tool?: Tool }) {
  const [pad, dispatch] = useReducer(padReducer, start)
  const ref = useRef<(() => Op | null) | null>(null)
  useEffect(() => {
    seen = pad.ops
    pending = ref
  })
  return (
    <>
      <DrawPad pad={pad} dispatch={dispatch} tool={tool} color={0} width={1} label="Çizim alanı" locked={locked} pendingRef={ref} />
      <button type="button" onClick={() => dispatch({ type: 'undo' })}>
        Geri al
      </button>
    </>
  )
}

beforeEach(() => {
  calls = []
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

const one: Pad = { ops: [{ t: 's', c: 0, w: 1, p: [1, 1, 9, 9] }], undone: [] }

it('a restored one-stroke drawing is drawn on white', () => {
  render(wrap(<Harness start={one} />))
  expect(calls).toContain('fillRect')
})

it('undo puts back the canvas from before the last op instead of drawing everything again', () => {
  render(wrap(<Harness />))
  line()
  calls = []
  fireEvent.click(screen.getByRole('button', { name: 'Geri al' }))
  expect(seen).toEqual([])
  expect(calls).toContain('putImageData')
  expect(calls).not.toContain('fillRect')
})

it('undo while a finger is still drawing drops that stroke', () => {
  render(wrap(<Harness start={one} />))
  fireEvent.pointerDown(pad(), at(10, 10, { pointerType: 'touch' }))
  fireEvent.pointerMove(pad(), at(50, 50, { pointerType: 'touch' }))
  fireEvent.click(screen.getByRole('button', { name: 'Geri al' }))
  fireEvent.pointerUp(pad(), at(50, 50, { pointerType: 'touch' }))
  expect(seen).toEqual([])
})

it('a bucket tap on the far edge lands inside the canvas', () => {
  render(wrap(<Harness tool="fill" />))
  fireEvent.pointerDown(pad(), at(800, 800))
  expect(seen).toEqual([{ t: 'f', c: 0, x: 799, y: 799 }])
})
