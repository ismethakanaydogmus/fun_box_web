/// <reference types="node" />
import { readFileSync } from 'node:fs'
import { describe, expect, it } from 'vitest'
import catalog from './catalog.json'

type Entry = (typeof catalog)[number]
const all = catalog as Entry[]
const count = (f: (a: Entry) => boolean) => all.filter(f).length
const facialHair = (a: Entry) => a.beard || a.mustache

describe('Ben Kimim avatar catalog', () => {
  it('has 64 avatars with unique ids b01..b64 and unique names', () => {
    expect(all.map((a) => a.id)).toEqual(Array.from({ length: 64 }, (_, i) => `b${String(i + 1).padStart(2, '0')}`))
    expect(new Set(all.map((a) => a.name)).size).toBe(64)
  })

  it('half are women', () => {
    expect(count((a) => a.gender === 'k')).toBe(32)
    expect(count((a) => a.gender === 'e')).toBe(32)
  })

  it('every avatar has its svg', () => {
    const files = Object.keys(import.meta.glob('./*.svg'))
    expect(files.sort()).toEqual(all.map((a) => `./${a.id}.svg`))
  })

  it('traits are consistent', () => {
    for (const a of all) {
      expect(a.hairColor === null, a.id).toBe(a.hair === 'kel')
      if (a.hat) expect(a.hair, a.id).not.toBe('kel')
      if (a.gender === 'k') expect(facialHair(a), a.id).toBe(false)
      if (a.hairColor === 'beyaz') expect(a.age, a.id).toBe('yasli')
    }
  })

  it('each yes/no trait is on 30–50% of the pool', () => {
    const traits: [string, (a: Entry) => boolean][] = [
      ['yasli', (a) => a.age === 'yasli'],
      ['glasses', (a) => a.glasses],
      ['hat', (a) => a.hat],
      ['facialHair', facialHair],
      ['earrings', (a) => a.earrings],
    ]
    for (const [name, f] of traits) {
      const n = count(f)
      expect(n, name).toBeGreaterThanOrEqual(19)
      expect(n, name).toBeLessThanOrEqual(32)
    }
  })

  it('each hair color on at least 8 avatars, each skin tone on at least 10', () => {
    for (const c of ['siyah', 'kahve', 'sari', 'kizil', 'beyaz']) expect(count((a) => a.hairColor === c), c).toBeGreaterThanOrEqual(8)
    for (const s of [0, 1, 2, 3, 4]) expect(count((a) => a.skin === s), `skin ${s}`).toBeGreaterThanOrEqual(10)
  })

  it('trait combinations are unique', () => {
    const keys = all.map((a) => JSON.stringify([a.gender, a.age, a.hair, a.hairColor, a.glasses, a.hat, a.beard, a.mustache, a.earrings]))
    expect(new Set(keys).size).toBe(64)
  })

  it('server catalog matches', () => {
    const cs = readFileSync('../api/FunBox.Api/Games/BenKimim/BenKimimCatalog.g.cs', 'utf8')
    const rows = [...cs.matchAll(/new\("(b\d\d)", "([^"]+)"/g)].map((m) => [m[1], m[2]])
    expect(rows).toEqual(all.map((a) => [a.id, a.name]))
  })
})
