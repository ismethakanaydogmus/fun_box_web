import { describe, expect, it } from 'vitest'
import { roomView, user } from '../test/fakes'
import { isNewerRoom, retryDelay } from './realtime'

describe('retryDelay', () => {
  it('backs off quickly at first', () => expect([0, 1, 2, 3].map(retryDelay)).toEqual([0, 2000, 5000, 10000]))
  it('never gives up, capped at 30 s', () => expect([6, 20, 500].map(retryDelay)).toEqual([30000, 30000, 30000]))
})

describe('isNewerRoom', () => {
  const v = (code: string, version: number) => ({ ...roomView(code, [{ u: user('ali', 1000) }]), version })
  it('accepts the first state', () => expect(isNewerRoom(null, v('11111111', 1))).toBe(true))
  it('accepts a higher version', () => expect(isNewerRoom(v('11111111', 3), v('11111111', 4))).toBe(true))
  it('drops an older or repeated version', () => {
    expect(isNewerRoom(v('11111111', 4), v('11111111', 3))).toBe(false)
    expect(isNewerRoom(v('11111111', 4), v('11111111', 4))).toBe(false)
  })
  it('accepts any version of a different room', () => expect(isNewerRoom(v('11111111', 9), v('22222222', 1))).toBe(true))
})
