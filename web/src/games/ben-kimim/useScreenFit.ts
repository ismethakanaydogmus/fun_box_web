import { useEffect, useLayoutEffect, useState, type RefObject } from 'react'

/** The visible height in px: on a phone it shrinks while the keyboard is open. */
function useViewportHeight() {
  const read = () => window.visualViewport?.height ?? window.innerHeight
  const [height, setHeight] = useState(read)
  useEffect(() => {
    const vv = window.visualViewport
    const update = () => setHeight(read())
    vv?.addEventListener('resize', update)
    window.addEventListener('resize', update)
    return () => {
      vv?.removeEventListener('resize', update)
      window.removeEventListener('resize', update)
    }
  }, [])
  return height
}

/**
 * The height that makes the element at `ref` end at the bottom of the screen; the room's links below it stay on the
 * page, a scroll away. A screen too short for `min` gives `min`.
 */
export function useScreenFit(ref: RefObject<HTMLElement | null>, min = 480) {
  const vh = useViewportHeight()
  const [top, setTop] = useState(0)
  useLayoutEffect(() => {
    const el = ref.current
    if (!el) return
    // eslint-disable-next-line react/set-state-in-effect -- measured from the laid-out page
    setTop(el.getBoundingClientRect().top + window.scrollY)
  }, [vh, ref])
  return Math.max(min, Math.floor(vh - top - 12))
}
