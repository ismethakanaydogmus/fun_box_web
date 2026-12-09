import { useEffect, useState } from 'react'

/**
 * Counts down locally from the server's remaining time. Restarts on every new state from the server (`stamp`),
 * not only when the number changes: two states in a row can report the same remaining time.
 */
export function useCountdown(ms: number, stamp: unknown) {
  const [left, setLeft] = useState(ms)
  useEffect(() => {
    const end = Date.now() + ms
    setLeft(ms)
    if (ms <= 0) return
    const id = setInterval(() => {
      const rest = Math.max(0, end - Date.now())
      setLeft(rest)
      if (rest === 0) clearInterval(id)
    }, 250)
    return () => clearInterval(id)
  }, [ms, stamp])
  return left
}
