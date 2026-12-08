import { useRealtime } from '../lib/realtime'

/** A thin strip at the top while the live connection is down, so a frozen room never looks current. */
export function ConnectionBanner() {
  const { status, reconnect } = useRealtime()
  if (status !== 'reconnecting' && status !== 'offline') return null
  return (
    <div role="status" className="sticky top-0 z-40 flex items-center justify-center gap-3 bg-mustard px-4 py-2 text-sm font-semibold text-ink">
      {status === 'reconnecting' ? (
        'Bağlantı yeniden kuruluyor…'
      ) : (
        <>
          Bağlantı koptu.
          <button type="button" onClick={reconnect} className="underline underline-offset-2">
            Yeniden bağlan
          </button>
        </>
      )}
    </div>
  )
}
