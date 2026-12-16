/// <reference types="node" />
import { readFileSync } from 'node:fs'
import { describe, expect, it } from 'vitest'
import catalog from './catalog.json'

type Entry = {
  id: string
  name: string
  gender: string
  hair: string
  hairColor: string
  glasses: boolean
  hat: boolean
  earrings: boolean
  facialHair: string | null
  shirt: string
  scarf: boolean
  stripes: boolean
  tie: boolean
  skin: number
}
const all = catalog as unknown as Entry[]
const count = (f: (a: Entry) => boolean) => all.filter(f).length
const countBy = (f: (a: Entry) => unknown) => {
  const m: Record<string, number> = {}
  for (const a of all) m[String(f(a))] = (m[String(f(a))] ?? 0) + 1
  return m
}

/** The eleven traits a player can ask about. */
const ASKED: ((a: Entry) => unknown)[] = [
  (a) => a.gender,
  (a) => a.hairColor,
  (a) => a.hair,
  (a) => a.glasses,
  (a) => a.hat,
  (a) => a.earrings,
  (a) => a.facialHair !== null,
  (a) => a.shirt,
  (a) => a.scarf,
  (a) => a.stripes,
  (a) => a.tie,
]
const distance = (a: Entry, b: Entry) => ASKED.filter((f) => f(a) !== f(b)).length

describe('Ben Kimim avatar catalog', () => {
  it('has 64 avatars with unique ids b01..b64 and unique names', () => {
    expect(all.map((a) => a.id)).toEqual(Array.from({ length: 64 }, (_, i) => `b${String(i + 1).padStart(2, '0')}`))
    expect(new Set(all.map((a) => a.name)).size).toBe(64)
  })

  it('half are women, alternating', () => {
    expect(count((a) => a.gender === 'k')).toBe(32)
    all.forEach((a, i) => expect(a.gender, a.id).toBe(i % 2 === 0 ? 'k' : 'e'))
  })

  it('exact trait counts', () => {
    expect(countBy((a) => a.hairColor)).toEqual({ siyah: 13, kahve: 13, sari: 13, kizil: 13, beyaz: 12 })
    expect(countBy((a) => a.hair)).toEqual({ kisa: 16, uzun: 16, kivircik: 16, topuz: 16 })
    expect(countBy((a) => a.shirt)).toEqual({ kirmizi: 16, yesil: 16, mavi: 16, hardal: 16 })
    for (const k of ['glasses', 'hat', 'earrings', 'scarf', 'stripes', 'tie'] as const) expect(count((a) => a[k]), k).toBe(32)
    expect(count((a) => a.gender === 'e' && a.facialHair !== null)).toBe(16)
  })

  it('every pair differs in at least four asked traits', () => {
    for (let i = 0; i < all.length; i++)
      for (let j = i + 1; j < all.length; j++)
        expect(distance(all[i], all[j]), `${all[i].name} / ${all[j].name}`).toBeGreaterThanOrEqual(4)
  })

  it('no bun under a hat, no facial hair on women', () => {
    for (const a of all) {
      if (a.hat) expect(a.hair, a.id).not.toBe('topuz')
      if (a.gender === 'k') expect(a.facialHair, a.id).toBeNull()
      if (a.facialHair !== null) expect(['sakal', 'biyik']).toContain(a.facialHair)
    }
  })

  it('skin tones spread', () => {
    for (const n of Object.values(countBy((a) => a.skin))) expect([12, 13]).toContain(n)
    expect(Object.keys(countBy((a) => a.skin)).sort()).toEqual(['0', '1', '2', '3', '4'])
  })

  it('every avatar has its svg', () => {
    const files = Object.keys(import.meta.glob('./*.svg'))
    expect(files.sort()).toEqual(all.map((a) => `./${a.id}.svg`))
  })

  it('server catalog matches field by field', () => {
    const cs = readFileSync('../api/FunBox.Api/Games/BenKimim/BenKimimCatalog.g.cs', 'utf8')
    const rows = [...cs.matchAll(/^ +new\((.+)\),$/gm)].map((m) => m[1])
    const cs1 = (v: unknown) => (v === null ? 'null' : typeof v === 'string' ? `"${v}"` : String(v))
    const want = all.map((a) =>
      [a.id, a.name, a.gender, a.hair, a.hairColor, a.glasses, a.hat, a.earrings, a.facialHair, a.shirt, a.scarf, a.stripes, a.tie, a.skin]
        .map(cs1)
        .join(', '),
    )
    expect(rows).toEqual(want)
  })
})
