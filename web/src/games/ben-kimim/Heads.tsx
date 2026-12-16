import { avatarName } from './avatars'
import { Portrait } from './Portrait'
import type { BkSeat, BkStatus } from './types'

const MARK: Record<BkStatus, { label: string; sign: string; tone: string } | null> = {
  playing: null,
  found: { label: 'buldu', sign: '✓', tone: 'bg-felt text-card' },
  out: { label: 'elendi', sign: '✗', tone: 'bg-brick text-card' },
  left: { label: 'ayrıldı', sign: 'ayrıldı', tone: 'bg-ink-soft text-card' },
}

/** Who is on everyone's head, by player; mine is a question mark. The player on turn is ringed. */
export function Heads({ seats, turnUser, meId }: { seats: BkSeat[]; turnUser: string | null; meId?: string }) {
  return (
    <ul aria-label="Kafalar" className="flex min-w-0 flex-1 gap-3 overflow-x-auto py-2 pl-1">
      {seats.map((s) => {
        const mine = s.user.id === meId
        const mark = MARK[s.status]
        const name = mine ? 'Sen' : s.user.username
        return (
          <li
            key={s.user.id}
            aria-label={mark ? `${name}, ${mark.label}` : name}
            className={`relative shrink-0 rounded-2xl p-1 ${s.user.id === turnUser ? 'bg-mustard/40 ring-2 ring-mustard' : ''} ${
              s.connected ? '' : 'opacity-50'
            }`}
          >
            <Portrait id={s.avatar} hidden={s.avatar === null} size={56} label={name} />
            {s.avatar && !mine && <span className="block w-14 truncate text-center text-[0.7rem] leading-tight text-ink-soft">{avatarName(s.avatar)}</span>}
            {mark && (
              <span
                aria-hidden
                className={`absolute -top-1 -right-1 rounded-full border-2 border-ink px-1.5 text-xs leading-5 font-bold ${mark.tone}`}
              >
                {mark.sign}
              </span>
            )}
          </li>
        )
      })}
    </ul>
  )
}
