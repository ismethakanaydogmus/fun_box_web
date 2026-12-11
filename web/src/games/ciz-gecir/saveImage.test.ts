import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { saveImage } from './saveImage'

const ctx = new Proxy({}, { get: () => () => ({ data: new Uint8ClampedArray(4) }) })

beforeEach(() => {
  vi.spyOn(HTMLCanvasElement.prototype, 'getContext').mockReturnValue(ctx as unknown as CanvasRenderingContext2D)
  vi.spyOn(HTMLCanvasElement.prototype, 'toBlob').mockImplementation((cb) => cb(new Blob(['png'], { type: 'image/png' })))
  URL.createObjectURL = vi.fn(() => 'blob:x')
  URL.revokeObjectURL = vi.fn()
})
afterEach(() => {
  vi.restoreAllMocks()
  vi.unstubAllGlobals()
})

it('downloads instead when the share menu refuses (as Safari does after a delay)', async () => {
  const click = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => {})
  vi.stubGlobal('navigator', { ...navigator, canShare: () => true, share: vi.fn().mockRejectedValue(new DOMException('no', 'NotAllowedError')) })
  await saveImage([], 'resim')
  expect(click).toHaveBeenCalledTimes(1)
})

it('does nothing more when the person closes the share menu', async () => {
  const click = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => {})
  vi.stubGlobal('navigator', { ...navigator, canShare: () => true, share: vi.fn().mockRejectedValue(new DOMException('no', 'AbortError')) })
  await saveImage([], 'resim')
  expect(click).not.toHaveBeenCalled()
})
