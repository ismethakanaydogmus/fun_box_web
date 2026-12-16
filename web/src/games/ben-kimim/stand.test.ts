import { describe, expect, it } from 'vitest'
import { faceHeight, LABEL, LEDGE, standLayout, tiers, type Stand } from './stand'

const height = (s: Stand) => s.rows * (faceHeight(s.card) + LABEL + s.ledge + s.gap)

describe('standLayout', () => {
  it('picks the shelf count that gives the biggest cards', () => {
    expect(standLayout(24, 320, 460)).toMatchObject({ cols: 5, rows: 5, card: 57 })
    expect(standLayout(28, 320, 460)).toMatchObject({ cols: 6, rows: 5, card: 50 })
    expect(standLayout(32, 320, 460)).toMatchObject({ cols: 6, rows: 6, card: 44 })
  })

  it('a wide, short box: fewer shelves, more on each', () => {
    expect(standLayout(24, 700, 360)).toMatchObject({ cols: 8, rows: 3 })
  })

  it('a roomy box keeps the full shelf lip and gap', () => {
    expect(standLayout(32, 320, 460)).toMatchObject({ ledge: LEDGE, gap: 4 })
  })

  it('32 people fit a 360×640 phone even under a two-line action bar: shelves close up, faces stay 32 px', () => {
    const s = standLayout(32, 320, 233)
    expect(s.card).toBeGreaterThanOrEqual(32)
    expect(s.ledge).toBeLessThan(LEDGE)
    expect(height(s)).toBeLessThanOrEqual(233)
  })

  it('rounding never makes the shelves a pixel taller than the box', () => {
    for (const n of [24, 28, 32])
      for (let h = 200; h <= 700; h++) {
        const s = standLayout(n, 320, h)
        if (s.card > 30) expect(height(s), `${n} in ${h}`).toBeLessThanOrEqual(h)
      }
  })

  it('never smaller than 30 px, even if the screen is tiny', () => {
    expect(standLayout(32, 320, 150).card).toBe(30)
  })
})

describe('tiers', () => {
  it('fills shelves from the top; the last one may be shorter', () => {
    expect(tiers(['a', 'b', 'c', 'd', 'e'], 2)).toEqual([['a', 'b'], ['c', 'd'], ['e']])
  })
})
