import { useLayoutEffect, useState, type RefObject } from 'react'

/** The box's size, kept up to date; a fallback until it is measured (or where nothing can measure, as in tests). */
export function useBoxSize(ref: RefObject<HTMLElement | null>, fallback = { width: 320, height: 460 }) {
  const [size, setSize] = useState(fallback)
  useLayoutEffect(() => {
    const el = ref.current
    if (!el || typeof ResizeObserver === 'undefined') return
    const read = () => {
      const { width, height } = el.getBoundingClientRect()
      if (width > 0 && height > 0) setSize((s) => (s.width === width && s.height === height ? s : { width, height }))
    }
    read()
    const ro = new ResizeObserver(read)
    ro.observe(el)
    return () => ro.disconnect()
  }, [ref])
  return size
}
