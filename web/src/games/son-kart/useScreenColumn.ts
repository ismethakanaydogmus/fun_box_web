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
 * The height that makes the column at `ref` end at the bottom of the screen, with the room's own links below it
 * still on the page; on a screen too short for `min` the column takes the whole screen instead.
 */
export function useScreenColumn(ref: RefObject<HTMLElement | null>, min = 480) {
  const vh = useViewportHeight()
  const [around, setAround] = useState({ top: 0, below: 0 })
  useLayoutEffect(() => {
    const el = ref.current
    if (!el) return
    // eslint-disable-next-line react/set-state-in-effect -- measured from the laid-out page
    setAround({ top: el.getBoundingClientRect().top + window.scrollY, below: spaceBelow(el) })
  }, [vh, ref])
  const fit = vh - around.top - around.below
  return fit >= min ? fit : vh
}

/** What the page puts under the column: the room's links, gaps and padding (fixed and absolute layers do not count). */
function spaceBelow(el: HTMLElement) {
  const parent = el.parentElement
  if (!parent) return 0
  const gap = parseFloat(getComputedStyle(parent).rowGap) || 0
  let space = 0
  for (let n = el.nextElementSibling; n; n = n.nextElementSibling) {
    const pos = getComputedStyle(n).position
    if (pos === 'fixed' || pos === 'absolute') continue
    const box = n.getBoundingClientRect().height
    if (box > 0) space += box + gap
  }
  let up: HTMLElement | null = parent
  while (up && up !== document.body) {
    space += parseFloat(getComputedStyle(up).paddingBottom) || 0
    up = up.parentElement
  }
  return space
}
