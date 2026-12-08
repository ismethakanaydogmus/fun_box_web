import { useCallback, useEffect, useState, type FormEvent } from 'react'
import { apiFetch } from '../lib/api'
import { fetchFriends, sendFriendRequest } from '../lib/friends'
import { useRealtime } from '../lib/realtime'
import type { FriendsResponse, FriendStatus } from '../lib/types'
import { Avatar } from '../ui/Avatar'
import { Button } from '../ui/Button'
import { Field } from '../ui/Field'
import { Shell } from '../ui/Shell'
import { StatusLabel } from '../ui/StatusDot'
import { useToast } from '../ui/Toast'

export function parseNameTag(input: string): { username: string; tag: number } | null {
  const m = /^([a-zA-ZçğıöşüÇĞİÖŞÜ0-9_]{3,20})#(\d{4})$/.exec(input.trim())
  return m ? { username: m[1], tag: Number(m[2]) } : null
}

export default function Friends() {
  const { friendStatus, friendsVersion } = useRealtime()
  const toast = useToast()
  const [data, setData] = useState<FriendsResponse | null>(null)
  const [input, setInput] = useState('')
  const [formError, setFormError] = useState<string | null>(null)
  const [formResult, setFormResult] = useState<string | null>(null)

  const load = useCallback(() => {
    fetchFriends().then(setData, (e: Error) => toast(e.message, 'error'))
  }, [toast])

  useEffect(load, [load, friendsVersion])

  async function add(e: FormEvent) {
    e.preventDefault()
    setFormResult(null)
    const target = parseNameTag(input)
    if (!target) return setFormError('Ad#ID biçiminde yaz, ör. hakan#4821')
    setFormError(null)
    try {
      setFormResult(await sendFriendRequest(target))
      setInput('')
      load()
    } catch (err) {
      setFormError((err as Error).message)
    }
  }

  async function act(path: string, method: string, done: string) {
    try {
      await apiFetch(path, { method })
      toast(done)
      load()
    } catch (err) {
      toast((err as Error).message, 'error')
    }
  }

  const statusOf = (id: string, fallback: FriendStatus) => friendStatus[id] ?? fallback

  return (
    <Shell>
      <h1 className="pt-2 text-3xl font-bold">Arkadaşlar</h1>

      <form onSubmit={add} className="piece flex flex-col gap-3 p-5" noValidate>
        <Field
          label="Arkadaş ekle"
          placeholder="ali#4821"
          autoCapitalize="none"
          autoComplete="off"
          value={input}
          onChange={(e) => setInput(e.target.value)}
          hint={formResult ?? 'Arkadaşının kullanıcı adını ve 4 haneli ID’sini yaz.'}
          error={formError}
        />
        <Button type="submit" variant="primary">
          İstek gönder
        </Button>
      </form>

      {data && data.incoming.length > 0 && (
        <section className="flex flex-col gap-3">
          <h2 className="text-xl font-bold">Gelen istekler</h2>
          <ul className="flex flex-col gap-3">
            {data.incoming.map((r) => (
              <li key={r.id} className="piece flex items-center gap-3 p-3">
                <Avatar user={r.from} size={44} />
                <span className="flex-1 font-semibold">
                  {r.from.username}
                  <span className="font-normal text-ink-soft">#{r.from.tag}</span>
                </span>
                <Button variant="primary" className="min-h-10 px-3" onClick={() => act(`/api/friends/requests/${r.id}/accept`, 'POST', 'Artık arkadaşsınız')}>
                  Kabul et
                </Button>
                <Button className="min-h-10 px-3" onClick={() => act(`/api/friends/requests/${r.id}/decline`, 'POST', 'İstek reddedildi')}>
                  Reddet
                </Button>
              </li>
            ))}
          </ul>
        </section>
      )}

      <section className="flex flex-col gap-3">
        <h2 className="text-xl font-bold">Arkadaşların</h2>
        {data && data.friends.length === 0 && (
          <p className="text-ink-soft">Henüz arkadaşın yok. Yukarıdan ad#ID ile ekleyebilir ya da odada birinin fotoğrafına dokunabilirsin.</p>
        )}
        <ul className="flex flex-col gap-3">
          {data?.friends.map((f) => (
            <li key={f.user.id} className="piece flex items-center gap-3 p-3">
              <Avatar user={f.user} size={44} />
              <span className="flex flex-1 flex-col">
                <span className="font-semibold">
                  {f.user.username}
                  <span className="font-normal text-ink-soft">#{f.user.tag}</span>
                </span>
                <StatusLabel status={statusOf(f.user.id, f.status)} />
              </span>
              <Button
                className="min-h-10 px-3 text-sm"
                onClick={() => confirm(`${f.user.username} arkadaşlarından çıkarılsın mı?`) && act(`/api/friends/${f.user.id}`, 'DELETE', 'Arkadaşlıktan çıkarıldı')}
              >
                Çıkar
              </Button>
            </li>
          ))}
        </ul>
      </section>

      {data && data.outgoing.length > 0 && (
        <section className="flex flex-col gap-2">
          <h2 className="text-xl font-bold">Gönderdiğin istekler</h2>
          <ul className="flex flex-col gap-1 text-ink-soft">
            {data.outgoing.map((r) => (
              <li key={r.id}>
                {r.to.username}#{r.to.tag} yanıt bekliyor
              </li>
            ))}
          </ul>
        </section>
      )}
    </Shell>
  )
}
