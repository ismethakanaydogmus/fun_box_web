import { useEffect, useState } from 'react'
import { fetchFriends, requestFriend, sendResultText } from '../lib/friends'
import type { UserDto } from '../lib/types'
import { Avatar } from './Avatar'
import { Button } from './Button'
import { Sheet } from './Sheet'

type Relation = 'loading' | 'friend' | 'sent' | 'received' | 'none'

export function PlayerSheet({ player, onClose }: { player: UserDto; onClose: () => void }) {
  const [relation, setRelation] = useState<Relation>('loading')
  const [message, setMessage] = useState<string | null>(null)

  useEffect(() => {
    fetchFriends().then(
      (f) =>
        setRelation(
          f.friends.some((x) => x.user.id === player.id)
            ? 'friend'
            : f.outgoing.some((r) => r.to.id === player.id)
              ? 'sent'
              : f.incoming.some((r) => r.from.id === player.id)
                ? 'received'
                : 'none',
        ),
      () => setRelation('none'),
    )
  }, [player.id])

  async function add() {
    try {
      const result = await requestFriend({ userId: player.id })
      setMessage(sendResultText[result])
      setRelation(result === 'Sent' || result === 'AlreadyPending' ? 'sent' : 'friend')
    } catch (e) {
      setMessage((e as Error).message)
    }
  }

  return (
    <Sheet title="Oyuncu" onClose={onClose}>
      <div className="flex items-center gap-4">
        <Avatar user={player} size={72} />
        <p className="font-display text-2xl font-bold">
          {player.username}
          <span className="font-sans text-base font-normal text-ink-soft">#{player.tag}</span>
        </p>
      </div>
      {relation === 'friend' && <p className="font-semibold text-felt">Arkadaşsınız</p>}
      {relation === 'sent' && <p className="font-semibold text-ink-soft">{message ?? 'İstek gönderildi'}</p>}
      {(relation === 'none' || relation === 'received') && (
        <Button variant="primary" onClick={add}>
          {relation === 'received' ? 'İsteği kabul et' : 'Arkadaş ekle'}
        </Button>
      )}
      {message && relation !== 'sent' && <p className="text-ink-soft">{message}</p>}
    </Sheet>
  )
}
