import type { FriendStatus } from '../lib/types'

const styles: Record<FriendStatus, { color: string; label: string }> = {
  online: { color: 'bg-felt', label: 'Çevrimiçi' },
  inRoom: { color: 'bg-brick', label: 'Odada' },
  offline: { color: 'bg-ink-soft/40', label: 'Çevrimdışı' },
}

export function StatusLabel({ status }: { status: FriendStatus }) {
  const s = styles[status]
  return (
    <span className="inline-flex items-center gap-1.5 text-xs text-ink-soft">
      <span aria-hidden className={`h-2.5 w-2.5 rounded-full border border-ink ${s.color}`} />
      {s.label}
    </span>
  )
}
