import { describe, expect, it } from 'vitest'
import { centerSquareCrop } from './image'

describe('centerSquareCrop', () => {
  it('crops the sides of a landscape image', () => {
    expect(centerSquareCrop(400, 300)).toEqual({ sx: 50, sy: 0, size: 300 })
  })

  it('crops the top and bottom of a portrait image', () => {
    expect(centerSquareCrop(300, 500)).toEqual({ sx: 0, sy: 100, size: 300 })
  })

  it('keeps a square image whole', () => {
    expect(centerSquareCrop(256, 256)).toEqual({ sx: 0, sy: 0, size: 256 })
  })
})
