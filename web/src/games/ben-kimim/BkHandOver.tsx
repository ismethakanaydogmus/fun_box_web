import { useRef, useState } from 'react'
import { Button } from '../../ui/Button'
import { useGameAction } from '../useGameAction'
import { avatarName } from './avatars'
import { Standings } from './parts'
import { Portrait } from './Portrait'
import type { BkStatus, BkView } from './types'

const RESULT: Record<BkStatus, string> = { found: 'buldu', out: 'elendi', left: 'ayrıldı', playing: 'bulamadı' }
const TONE: Record<BkStatus, string> = { found: 'text-felt', out: 'text-brick', left: 'text-ink-soft', playing: 'text-ink-soft' }

/** Between hands: every head turned over, how each player did, the totals; the host moves on. */
export function BkHandOver({ view }: { view: BkView }) {
  const act = useGameAction()
  const [busy, setBusy] = useState(false)
  const sent = useRef(false)
  const last = view.hand >= view.settings.hands

  async function next() {
    if (sent.current) return
    sent.current = true
    setBusy(true)
    if (!(await act('next', { hand: view.hand }))) {
      sent.current = false
      setBusy(false)
    }
  }

  return (
    <div className="flex flex-col gap-5 pb-4">
      <h2 className="deal-in text-center font-display text-3xl font-black">{`${view.hand}. el bitti`}</h2>
      <ul aria-label="Bu el" className="flex flex-col gap-2">
        {view.seats.map((s) => {
          const who = s.avatar ? avatarName(s.avatar) : '?'
          return (
            <li
              key={s.user.id}
              aria-label={`${s.user.username}: ${who}, ${RESULT[s.status]}, ${s.questions} soru, +${s.handPoints}`}
              className="piece flex items-center gap-3 p-2"
            >
              <Portrait id={s.avatar} size={52} />
              <div className="flex min-w-0 flex-1 flex-col">
                <span className="truncate font-semibold">{s.user.username}</span>
                <span className="text-sm">
                  <span className={`font-semibold ${TONE[s.status]}`}>{RESULT[s.status]}</span>
                  <span className="text-ink-soft"> · </span>
                  <span className="text-ink-soft">{`${s.questions} soru`}</span>
                </span>
              </div>
              <span className="font-display text-xl font-black tabular-nums">{`+${s.handPoints}`}</span>
            </li>
          )
        })}
      </ul>
      <Standings seats={view.seats} />
      {view.isHost ? (
        <Button variant="primary" disabled={busy} className="sticky bottom-[max(1rem,env(safe-area-inset-bottom))]" onClick={next}>
          {last ? 'Sonuçları gör' : 'Sonraki el'}
        </Button>
      ) : (
        <p className="text-center text-sm text-ink-soft">Oda sahibi sonraki ele geçecek.</p>
      )}
    </div>
  )
}
