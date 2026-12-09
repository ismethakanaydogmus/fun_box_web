import { useEffect } from 'react'

/**
 * Keeps the phone's screen on while `active` (writing and scoring take a while without touching the screen).
 * The browser drops the lock when the page is hidden, so it is asked for again when the page comes back.
 * Browsers without the Wake Lock API are left alone.
 */
export function useWakeLock(active: boolean) {
  useEffect(() => {
    if (!active || !('wakeLock' in navigator)) return
    let lock: WakeLockSentinel | null = null
    let stopped = false
    const request = () =>
      navigator.wakeLock
        .request('screen')
        .then((l) => {
          if (stopped) void l.release()
          else lock = l
        })
        .catch(() => {})
    const onVisible = () => {
      if (document.visibilityState === 'visible') void request()
    }
    void request()
    document.addEventListener('visibilitychange', onVisible)
    return () => {
      stopped = true
      document.removeEventListener('visibilitychange', onVisible)
      lock?.release().catch(() => {})
    }
  }, [active])
}
