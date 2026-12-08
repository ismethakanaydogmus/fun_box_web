import { useEffect, useState } from 'react'
import { fetchFriends } from '../lib/friends'
import { useRealtime } from '../lib/realtime'
import type { FriendDto } from '../lib/types'
import { Avatar } from './Avatar'
import { Button } from './Button'
import { Sheet } from './Sheet'
import { StatusLabel } from './StatusDot'
import { useToast } from './Toast'

const inviteText: Record<string, string> = {
  ok: 'Davet gönderildi',
  offline: 'Arkadaşın şu an çevrimdışı',
  notFriend: 'Yalnızca arkadaşlarını davet edebilirsin',
  notInRoom: 'Önce odaya katıl',
}

export function InviteSheet({ onClose, roomPlayerIds }: { onClose: () => void; roomPlayerIds: string[] }) {
  const { invoke, friendStatus } = useRealtime()
  const toast = useToast()
  const [friends, setFriends] = useState<FriendDto[] | null>(null)
  const [sent, setSent] = useState<string[]>([])

  useEffect(() => {
    fetchFriends().then((f) => setFriends(f.friends), () => setFriends([]))
  }, [])

  const candidates = (friends ?? [])
    .filter((f) => !roomPlayerIds.includes(f.user.id))
    .map((f) => ({ ...f, status: friendStatus[f.user.id] ?? f.status }))
    .sort((a, b) => Number(a.status === 'offline') - Number(b.status === 'offline'))

  async function invite(id: string) {
    try {
      const r = await invoke<string>('Invite', id)
      toast(inviteText[r] ?? r, r === 'ok' ? 'info' : 'error')
      if (r === 'ok') setSent((s) => [...s, id])
    } catch (e) {
      toast((e as Error).message, 'error')
    }
  }

  return (
    <Sheet title="Arkadaş davet et" onClose={onClose}>
      {friends && candidates.length === 0 && (
        <p className="text-ink-soft">Davet edebileceğin arkadaş yok. Arkadaşlar sayfasından ad#ID ile ekleyebilirsin.</p>
      )}
      <ul className="flex flex-col gap-3">
        {candidates.map((f) => (
          <li key={f.user.id} className="flex items-center gap-3">
            <Avatar user={f.user} size={44} dim={f.status === 'offline'} />
            <span className="flex flex-1 flex-col">
              <span className="font-semibold">{f.user.username}</span>
              <StatusLabel status={f.status} />
            </span>
            <Button
              variant="primary"
              className="min-h-10 px-3"
              disabled={f.status === 'offline' || sent.includes(f.user.id)}
              onClick={() => invite(f.user.id)}
            >
              {sent.includes(f.user.id) ? 'Gönderildi' : 'Davet et'}
            </Button>
          </li>
        ))}
      </ul>
    </Sheet>
  )
}
