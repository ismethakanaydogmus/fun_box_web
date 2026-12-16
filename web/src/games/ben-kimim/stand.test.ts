import { describe, expect, it } from 'vitest'
import { standLayout, tiers } from './stand'

describe('standLayout', () => {
  it('picks the shelf count that gives the biggest cards', () => {
    expect(standLayout(24, 320, 460)).toEqual({ cols: 5, rows: 5, card: 57 })
    expect(standLayout(28, 320, 460)).toEqual({ cols: 6, rows: 5, card: 50 })
    expect(standLayout(32, 320, 460)).toEqual({ cols: 6, rows: 6, card: 44 })
  })

  it('a wide, short box: fewer shelves, more on each', () => {
    expect(standLayout(24, 700, 360)).toMatchObject({ cols: 8, rows: 3 })
  })

  it('never smaller than 34 px, even if the screen is tiny', () => {
    expect(standLayout(32, 320, 150).card).toBe(34)
  })
})

describe('tiers', () => {
  it('fills shelves from the top; the last one may be shorter', () => {
    expect(tiers(['a', 'b', 'c', 'd', 'e'], 2)).toEqual([['a', 'b'], ['c', 'd'], ['e']])
  })
})
