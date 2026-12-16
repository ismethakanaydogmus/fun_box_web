import { useEffect } from 'react'

/** While it is my turn and the tab is in the background, its title says so. */
export function useTurnTitle(myTurn: boolean) {
  useEffect(() => {
    if (!myTurn) return
    const original = document.title
    const apply = () => {
      document.title = document.hidden ? 'Sıra sende!' : original
    }
    apply()
    document.addEventListener('visibilitychange', apply)
    return () => {
      document.removeEventListener('visibilitychange', apply)
      document.title = original
    }
  }, [myTurn])
}
