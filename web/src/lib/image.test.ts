import { describe, expect, it } from 'vitest'
import { centerSquareCrop, encodeAvatar, MAX_AVATAR_BYTES } from './image'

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

describe('encodeAvatar', () => {
  // A fake canvas encoder: `supported` types come back as asked; others fall back to PNG like real browsers do.
  const encoder =
    (supported: string[], sizeAt: (q: number) => number = () => 1000) =>
    async (type: string, quality: number) =>
      new Blob([new Uint8Array(sizeAt(quality))], { type: supported.includes(type) ? type : 'image/png' })

  it('uses WebP when the browser can make it', async () => {
    expect((await encodeAvatar(encoder(['image/webp', 'image/jpeg']))).type).toBe('image/webp')
  })

  it('falls back to JPEG when the browser cannot make WebP (iPhone Safari)', async () => {
    expect((await encodeAvatar(encoder(['image/jpeg']))).type).toBe('image/jpeg')
  })

  it('lowers the quality until it fits', async () => {
    const blob = await encodeAvatar(encoder(['image/jpeg'], (q) => (q > 0.5 ? MAX_AVATAR_BYTES + 1 : 100)))
    expect(blob.size).toBe(100)
  })

  it('says so when neither format can be made', async () => {
    await expect(encodeAvatar(encoder([]))).rejects.toThrow('Bu tarayıcı fotoğrafı dönüştüremedi.')
  })
})
