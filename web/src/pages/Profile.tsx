import { useRef, useState } from 'react'
import { AVATAR_KEYS, avatarSrc } from '../assets/avatars'
import { apiFetch, json } from '../lib/api'
import { useAuth } from '../lib/auth'
import { toAvatarImage } from '../lib/image'
import type { UserDto } from '../lib/types'
import { Avatar } from '../ui/Avatar'
import { Button } from '../ui/Button'
import { Shell } from '../ui/Shell'
import { useToast } from '../ui/Toast'

export default function Profile() {
  const { user, setUser, logout } = useAuth()
  const toast = useToast()
  const fileInput = useRef<HTMLInputElement>(null)
  const [busy, setBusy] = useState(false)

  if (!user) return null
  const current = user.avatar

  async function run(action: () => Promise<UserDto>, done: string) {
    setBusy(true)
    try {
      setUser(await action())
      toast(done)
    } catch (e) {
      toast((e as Error).message, 'error')
    } finally {
      setBusy(false)
    }
  }

  const pickPreset = (key: string) =>
    run(() => apiFetch<UserDto>('/api/me/avatar/preset', { method: 'PUT', ...json({ key }) }), 'Avatar değişti')

  const remove = () => run(() => apiFetch<UserDto>('/api/me/avatar', { method: 'DELETE' }), 'Fotoğraf kaldırıldı')

  const upload = (file: File) =>
    run(async () => {
      const body = new FormData()
      const image = await toAvatarImage(file)
      body.append('file', image, image.type === 'image/jpeg' ? 'avatar.jpg' : 'avatar.webp')
      return apiFetch<UserDto>('/api/me/avatar/upload', { method: 'POST', body })
    }, 'Fotoğraf yüklendi')

  return (
    <Shell>
      <section className="flex flex-col items-center gap-4 pt-2 text-center">
        <div data-testid="profile-avatar">
          <Avatar user={user} size={128} />
        </div>
        <div>
          <h1 className="text-3xl font-bold">{user.username}</h1>
          <p className="text-ink-soft">#{user.tag}</p>
        </div>
        <div className="flex flex-wrap justify-center gap-3">
          <Button variant="primary" disabled={busy} onClick={() => fileInput.current?.click()}>
            Fotoğraf yükle
          </Button>
          {current.kind !== 'none' && (
            <Button disabled={busy} onClick={remove}>
              Fotoğrafı kaldır
            </Button>
          )}
        </div>
        <input
          ref={fileInput}
          type="file"
          accept="image/*"
          hidden
          onChange={(e) => {
            const f = e.target.files?.[0]
            e.target.value = ''
            if (f) upload(f)
          }}
        />
      </section>

      <section className="piece flex flex-col gap-4 p-5">
        <h2 className="text-xl font-bold">Hazır avatarlar</h2>
        <div className="grid grid-cols-4 gap-3 sm:grid-cols-6">
          {AVATAR_KEYS.map((key, i) => {
            const selected = current.kind === 'preset' && current.value === key
            return (
              <button
                key={key}
                aria-label={`Avatar ${i + 1}`}
                aria-pressed={selected}
                disabled={busy}
                onClick={() => pickPreset(key)}
                className={`press aspect-square overflow-hidden rounded-full border-2 border-ink ${selected ? 'shadow-[0_0_0_4px_var(--color-felt)]' : 'shadow-[2px_2px_0_var(--color-ink)]'}`}
              >
                <img src={avatarSrc(key)} alt="" className="h-full w-full" />
              </button>
            )
          })}
        </div>
      </section>

      <Button variant="danger" onClick={logout} className="self-center">
        Çıkış yap
      </Button>
    </Shell>
  )
}
