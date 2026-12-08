export const AVATAR_PX = 256
export const MAX_AVATAR_BYTES = 300 * 1024

export function centerSquareCrop(w: number, h: number): { sx: number; sy: number; size: number } {
  const size = Math.min(w, h)
  return { sx: Math.round((w - size) / 2), sy: Math.round((h - size) / 2), size }
}

/** Crops the photo to a centered square and encodes a 256×256 WebP under 300 KB. */
export async function toAvatarWebp(file: File): Promise<Blob> {
  const bitmap = await createImageBitmap(file)
  const { sx, sy, size } = centerSquareCrop(bitmap.width, bitmap.height)
  const canvas = document.createElement('canvas')
  canvas.width = canvas.height = AVATAR_PX
  canvas.getContext('2d')!.drawImage(bitmap, sx, sy, size, size, 0, 0, AVATAR_PX, AVATAR_PX)
  bitmap.close()

  for (let quality = 0.85; quality > 0.1; quality -= 0.1) {
    const blob = await new Promise<Blob | null>((r) => canvas.toBlob(r, 'image/webp', quality))
    if (!blob || blob.type !== 'image/webp') throw new Error('Bu tarayıcı fotoğrafı dönüştüremedi.')
    if (blob.size <= MAX_AVATAR_BYTES) return blob
  }
  throw new Error('Fotoğraf çok büyük, başka bir fotoğraf dene.')
}
