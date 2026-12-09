import { renderHook } from '@testing-library/react'
import { afterEach, expect, it, vi } from 'vitest'
import { useWakeLock } from './useWakeLock'

afterEach(() => vi.unstubAllGlobals())

function fakeWakeLock() {
  const release = vi.fn(async () => {})
  const request = vi.fn(async () => ({ release }))
  Object.defineProperty(navigator, 'wakeLock', { value: { request }, configurable: true })
  return { request, release }
}

it('keeps the screen on while active and lets go after', async () => {
  const { request, release } = fakeWakeLock()
  const { rerender } = renderHook(({ on }) => useWakeLock(on), { initialProps: { on: true } })
  await vi.waitFor(() => expect(request).toHaveBeenCalledWith('screen'))

  rerender({ on: false })

  await vi.waitFor(() => expect(release).toHaveBeenCalled())
  delete (navigator as { wakeLock?: unknown }).wakeLock
})

it('does nothing where the browser has no wake lock', () => {
  delete (navigator as { wakeLock?: unknown }).wakeLock
  expect(() => renderHook(() => useWakeLock(true))).not.toThrow()
})
