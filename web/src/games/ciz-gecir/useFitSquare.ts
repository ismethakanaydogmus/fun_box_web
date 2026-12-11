import { useLayoutEffect, useState, type RefObject } from 'react'

/** The side of the largest square that fits in `ref`'s box (null until measured, or where it can't be). */
export function useFitSquare(ref: RefObject<HTMLElement | null>) {
  const [side, setSide] = useState<number | null>(null)
  useLayoutEffect(() => {
    const el = ref.current
    if (!el || typeof ResizeObserver === 'undefined') return
    const ro = new ResizeObserver(([entry]) => {
      const { width, height } = entry.contentRect
      setSide(Math.floor(Math.min(width, height)))
    })
    ro.observe(el)
    return () => ro.disconnect()
  }, [ref])
  return side
}
