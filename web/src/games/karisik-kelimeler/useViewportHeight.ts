import { useEffect, useState } from 'react'

/** The visible height in px: on a phone it shrinks while the keyboard is open. */
export function useViewportHeight() {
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
