import { expect, it } from 'vitest'
import { MAX_OPS, PALETTE, WIDTHS, isBlank, padReducer, pointCount, simplify, type Pad } from './drawing'
import type { Op } from './types'

const line = (x: number): Op => ({ t: 's', c: 0, w: 1, p: [x, 0, x, 10] })
const empty: Pad = { ops: [], undone: [] }

it('has 18 colours, black and white first, and four widths', () => {
  expect(PALETTE).toHaveLength(18)
  expect(PALETTE[1]).toBe('#ffffff')
  expect(new Set(PALETTE).size).toBe(18)
  expect(WIDTHS).toEqual([4, 10, 22, 44])
})

it('simplify drops points closer than 2px and keeps the ends', () => {
  expect(simplify([0, 0, 1, 0, 1, 1, 5, 5, 5, 6, 6, 6])).toEqual([0, 0, 5, 5, 6, 6])
  expect(simplify([3, 3])).toEqual([3, 3])
  expect(simplify([3, 3, 3, 3])).toEqual([3, 3, 3, 3])
})

it('undo, redo and clear', () => {
  let pad = padReducer(padReducer(empty, { type: 'add', op: line(1) }), { type: 'add', op: line(2) })
  pad = padReducer(pad, { type: 'undo' })
  expect(pad.ops).toEqual([line(1)])
  expect(pad.undone).toEqual([line(2)])
  pad = padReducer(pad, { type: 'redo' })
  expect(pad.ops).toEqual([line(1), line(2)])
  pad = padReducer(pad, { type: 'undo' })
  pad = padReducer(pad, { type: 'add', op: line(3) })
  expect(pad.undone).toEqual([])
  expect(isBlank(pad.ops)).toBe(false)
  pad = padReducer(pad, { type: 'clear' })
  expect(isBlank(pad.ops)).toBe(true)
  pad = padReducer(pad, { type: 'undo' })
  expect(isBlank(pad.ops)).toBe(false)
  expect(padReducer(empty, { type: 'undo' })).toBe(empty)
  expect(padReducer(empty, { type: 'clear' })).toBe(empty)
})

it('counts points', () => {
  expect(pointCount([line(1), { t: 'c' }, { t: 'f', c: 1, x: 1, y: 1 }, { t: 's', c: 0, w: 0, p: [1, 1] }])).toBe(3)
})

it('clearing a drawing already at the op limit starts over instead of going past it', () => {
  const full: Pad = { ops: Array.from({ length: MAX_OPS }, (_, i) => line(i % 800)), undone: [] }
  const cleared = padReducer(full, { type: 'clear' })
  expect(cleared.ops.length).toBeLessThanOrEqual(MAX_OPS)
  expect(isBlank(cleared.ops)).toBe(true)
})
