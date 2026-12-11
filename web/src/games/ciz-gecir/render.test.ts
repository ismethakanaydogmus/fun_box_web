import { expect, it } from 'vitest'
import { floodFill } from './render'

const W = 20
function image() {
  const data = new Uint8ClampedArray(W * W * 4).fill(255)
  return { data, width: W, height: W }
}
const at = (img: ReturnType<typeof image>, x: number, y: number) => [...img.data.slice((y * W + x) * 4, (y * W + x) * 4 + 4)]
const paint = (img: ReturnType<typeof image>, x: number, y: number, rgba: number[]) => img.data.set(rgba, (y * W + x) * 4)

/** A black 1px square frame from (5,5) to (14,14). */
function framed() {
  const img = image()
  for (let i = 5; i <= 14; i++) {
    paint(img, i, 5, [0, 0, 0, 255])
    paint(img, i, 14, [0, 0, 0, 255])
    paint(img, 5, i, [0, 0, 0, 255])
    paint(img, 14, i, [0, 0, 0, 255])
  }
  return img
}

const RED: [number, number, number, number] = [255, 0, 0, 255]

it('fills a closed box and stops at its border', () => {
  const img = framed()
  floodFill(img, 10, 10, RED)
  expect(at(img, 10, 10)).toEqual(RED)
  expect(at(img, 6, 6)).toEqual(RED)
  expect(at(img, 13, 13)).toEqual(RED)
  expect(at(img, 2, 2)).toEqual([255, 255, 255, 255])
  expect(at(img, 18, 10)).toEqual([255, 255, 255, 255])
})

it('grows one pixel into the anti-aliased edge', () => {
  const img = framed()
  paint(img, 6, 10, [128, 128, 128, 255])
  floodFill(img, 10, 10, RED)
  expect(at(img, 6, 10)).toEqual(RED)
  // The 1px growth covers the frame's inside edge but never crosses it.
  expect(at(img, 4, 10)).toEqual([255, 255, 255, 255])
})

it('on the same colour does nothing', () => {
  const img = framed()
  floodFill(img, 10, 10, [255, 255, 255, 255])
  expect(at(img, 10, 10)).toEqual([255, 255, 255, 255])
  expect(at(img, 5, 5)).toEqual([0, 0, 0, 255])
})

it('outside the image does nothing', () => {
  const img = image()
  floodFill(img, 25, 3, RED)
  expect(at(img, 0, 0)).toEqual([255, 255, 255, 255])
})

it('a fill at the far edge (x or y = 800 on the real canvas) still fills', () => {
  const img = image()
  floodFill(img, 20, 20, RED)
  expect(at(img, 19, 19)).toEqual(RED)
  expect(at(img, 0, 0)).toEqual(RED)
})
