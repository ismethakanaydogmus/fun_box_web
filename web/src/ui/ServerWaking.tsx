import { useEffect, useState, type ReactNode } from 'react'
import { waitForServer } from '../lib/api'

/** Shows "Masa hazırlanıyor…" until the API answers; the free server may be asleep. */
export function ServerGate({ children }: { children: ReactNode }) {
  const [ready, setReady] = useState(false)
  const [slow, setSlow] = useState(false)

  useEffect(() => {
    const abort = new AbortController()
    const slowTimer = setTimeout(() => setSlow(true), 1500)
    waitForServer(abort.signal).then(() => !abort.signal.aborted && setReady(true))
    return () => {
      abort.abort()
      clearTimeout(slowTimer)
    }
  }, [])

  if (ready) return children
  if (!slow) return null
  return (
    <main className="grid min-h-dvh place-items-center p-6 text-center">
      <div className="flex flex-col items-center gap-5">
        <div className="relative h-20 w-16" aria-hidden>
          <span className="piece absolute inset-0 rotate-[-8deg] bg-brick" />
          <span className="piece absolute inset-0 rotate-[6deg] animate-pulse" />
        </div>
        <h1 className="text-2xl font-bold">Masa hazırlanıyor…</h1>
        <p className="max-w-xs text-ink-soft">Sunucu uykudan uyanıyor, bu bir dakika kadar sürebilir.</p>
      </div>
    </main>
  )
}
