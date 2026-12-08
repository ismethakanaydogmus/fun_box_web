import { useEffect, useState } from 'react'
import { useNavigate } from 'react-router'
import { useRealtime } from '../lib/realtime'
import type { InviteDto } from '../lib/types'
import { Avatar } from './Avatar'
import { Button } from './Button'
import { useToast } from './Toast'

function secondsLeft(invite: InviteDto) {
  return Math.max(0, Math.round((new Date(invite.expiresAt).getTime() - Date.now()) / 1000))
}

/** Shows incoming room invites on every page, newest on top. */
export function InviteToasts() {
  const { invites, invoke, dismissInvite } = useRealtime()
  const navigate = useNavigate()
  const toast = useToast()
  const [, tick] = useState(0)

  useEffect(() => {
    if (invites.length === 0) return
    const t = setInterval(() => tick((n) => n + 1), 1000)
    return () => clearInterval(t)
  }, [invites.length])

  useEffect(() => {
    invites.filter((i) => secondsLeft(i) === 0).forEach((i) => dismissInvite(i.id))
  })

  async function respond(invite: InviteDto, accept: boolean) {
    dismissInvite(invite.id)
    const r = await invoke<string>('RespondInvite', invite.id, accept).catch(() => 'expired')
    if (!accept) return
    if (r === 'expired' || r === 'declined') toast('Davetin süresi dolmuş', 'error')
    else navigate(`/oda/${r}`)
  }

  if (invites.length === 0) return null
  return (
    <div className="fixed inset-x-0 top-3 z-50 flex flex-col items-center gap-2 px-3">
      {[...invites].reverse().map((i) => (
        <div key={i.id} role="alert" className="piece deal-in flex w-full max-w-md items-center gap-3 p-3">
          <Avatar user={i.from} size={44} />
          <p className="flex-1 text-sm">
            <b>{i.from.username}</b> seni odaya çağırıyor
            <span className="block text-xs text-ink-soft">{secondsLeft(i)} sn</span>
          </p>
          <Button variant="primary" className="min-h-10 px-3" onClick={() => respond(i, true)}>
            Katıl
          </Button>
          <Button className="min-h-10 px-3" onClick={() => respond(i, false)}>
            Yoksay
          </Button>
        </div>
      ))}
    </div>
  )
}
