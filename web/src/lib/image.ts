export const AVATAR_PX = 256
export const MAX_AVATAR_BYTES = 300 * 1024

/** Formats the server accepts, best first. iPhone Safari can't make WebP, so JPEG is the fallback. */
const FORMATS = ['image/webp', 'image/jpeg']

export function centerSquareCrop(w: number, h: number): { sx: number; sy: number; size: number } {
  const size = Math.min(w, h)
  return { sx: Math.round((w - size) / 2), sy: Math.round((h - size) / 2), size }
}

type Encode = (type: string, quality: number) => Promise<Blob | null>

/**
 * Encodes in the first format the browser can make, lowering the quality until it fits under 300 KB.
 * A browser that can't make a format quietly returns PNG instead, so the blob's type tells.
 */
export async function encodeAvatar(encode: Encode): Promise<Blob> {
  for (const type of FORMATS) {
    if ((await encode(type, 0.85))?.type !== type) continue
    for (let quality = 0.85; quality > 0.1; quality -= 0.1) {
      const blob = await encode(type, quality)
      if (blob && blob.size <= MAX_AVATAR_BYTES) return blob
    }
    throw new Error('Fotoğraf çok büyük, başka bir fotoğraf dene.')
  }
  throw new Error('Bu tarayıcı fotoğrafı dönüştüremedi.')
}

/** Opens the photo; falls back to an <img> where createImageBitmap can't read it (some phone formats). */
async function decode(file: File): Promise<{ image: CanvasImageSource; width: number; height: number; close: () => void }> {
  try {
    const bitmap = await createImageBitmap(file)
    return { image: bitmap, width: bitmap.width, height: bitmap.height, close: () => bitmap.close() }
  } catch {
    const url = URL.createObjectURL(file)
    try {
      const img = new Image()
      img.src = url
      await img.decode()
      return { image: img, width: img.naturalWidth, height: img.naturalHeight, close: () => URL.revokeObjectURL(url) }
    } catch {
      URL.revokeObjectURL(url)
      throw new Error('Bu fotoğraf açılamadı, başka bir fotoğraf dene.')
    }
  }
}

/** Crops the photo to a centered square and encodes a 256×256 WebP (or JPEG) under 300 KB. */
export async function toAvatarImage(file: File): Promise<Blob> {
  const photo = await decode(file)
  const { sx, sy, size } = centerSquareCrop(photo.width, photo.height)
  const canvas = document.createElement('canvas')
  canvas.width = canvas.height = AVATAR_PX
  canvas.getContext('2d')!.drawImage(photo.image, sx, sy, size, size, 0, 0, AVATAR_PX, AVATAR_PX)
  photo.close()
  return encodeAvatar((type, quality) => new Promise((r) => canvas.toBlob(r, type, quality)))
}
