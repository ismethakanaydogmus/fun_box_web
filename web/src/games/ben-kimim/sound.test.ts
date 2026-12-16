import { afterEach, beforeEach, expect, it, vi } from 'vitest'

const started = vi.fn()
const param = () => ({ value: 0, setValueAtTime: vi.fn(), linearRampToValueAtTime: vi.fn(), exponentialRampToValueAtTime: vi.fn() })
class FakeAudio {
  state = 'running'
  currentTime = 0
  destination = {}
  resume = vi.fn(async () => {})
  createOscillator() {
    return { type: 'sine', frequency: param(), connect: (n: unknown) => n, start: started, stop: vi.fn() }
  }
  createGain() {
    return { gain: param(), connect: (n: unknown) => n }
  }
}

beforeEach(() => {
  vi.resetModules()
  started.mockClear()
})
afterEach(() => vi.unstubAllGlobals())

it('tension starts oscillators once primed', async () => {
  vi.stubGlobal('AudioContext', FakeAudio)
  const sound = await import('./sound')
  sound.prime()
  sound.tension(3000)
  expect(started).toHaveBeenCalled()
  started.mockClear()
  sound.win()
  sound.lose()
  expect(started).toHaveBeenCalled()
})

it('without Web Audio everything is silent and safe', async () => {
  vi.stubGlobal('AudioContext', undefined)
  const sound = await import('./sound')
  expect(() => {
    sound.prime()
    sound.tension(3000)
    sound.win()
    sound.lose()
  }).not.toThrow()
})
