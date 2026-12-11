import { SIZE } from './drawing'
import { renderOps } from './render'
import type { Op } from './types'

/** Saves a drawing as a PNG: through the phone's share menu where there is one, otherwise as a download. */
export async function saveImage(ops: Op[], name: string) {
  const canvas = document.createElement('canvas')
  canvas.width = canvas.height = SIZE
  const ctx = canvas.getContext('2d', { willReadFrequently: true })
  if (!ctx) return
  renderOps(ctx, ops)
  const blob = await new Promise<Blob | null>((resolve) => canvas.toBlob(resolve, 'image/png'))
  if (!blob) return
  const file = new File([blob], `${name}.png`, { type: 'image/png' })
  if (navigator.canShare?.({ files: [file] })) {
    try {
      await navigator.share({ files: [file], title: 'Çiz Geçir' })
      return
    } catch (e) {
      // Closing the menu is a choice; anything else (Safari refuses a share that comes too long after the tap) falls back to a download.
      if (e instanceof DOMException && e.name === 'AbortError') return
    }
  }
  const url = URL.createObjectURL(blob)
  const a = document.createElement('a')
  a.href = url
  a.download = file.name
  a.click()
  setTimeout(() => URL.revokeObjectURL(url), 1000)
}
