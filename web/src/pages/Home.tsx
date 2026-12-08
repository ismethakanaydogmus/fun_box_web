import { useState, type FormEvent } from 'react'
import { Link, useNavigate } from 'react-router'
import { apiFetch } from '../lib/api'
import { useAuth } from '../lib/auth'
import { useRealtime } from '../lib/realtime'
import { Button } from '../ui/Button'
import { Shell } from '../ui/Shell'
import { useToast } from '../ui/Toast'

export default function Home() {
  const { user } = useAuth()
  const { room } = useRealtime()
  const navigate = useNavigate()
  const toast = useToast()
  const [code, setCode] = useState('')
  const [creating, setCreating] = useState(false)

  async function createRoom() {
    setCreating(true)
    try {
      const { code } = await apiFetch<{ code: string }>('/api/rooms', { method: 'POST' })
      navigate(`/oda/${code}`)
    } catch (e) {
      toast((e as Error).message, 'error')
      setCreating(false)
    }
  }

  function join(e: FormEvent) {
    e.preventDefault()
    if (code.length === 8) navigate(`/oda/${code}`)
  }

  async function copyTag() {
    await navigator.clipboard?.writeText(`${user!.username}#${user!.tag}`)
    toast('Kullanıcı adın kopyalandı')
  }

  return (
    <Shell
      actions={
        <Link to="/arkadaslar" className="piece press px-3 py-2 text-sm font-semibold">
          Arkadaşlar
        </Link>
      }
    >
      <section className="flex flex-col gap-1 pt-4">
        <h1 className="text-3xl font-bold">Selam {user!.username}</h1>
        <button onClick={copyTag} className="self-start text-ink-soft underline decoration-dotted underline-offset-4">
          {user!.username}#{user!.tag}
        </button>
      </section>

      {room && (
        <Link to={`/oda/${room.code}`} className="piece press flex items-center justify-between bg-mustard px-5 py-4 font-semibold">
          <span>Odana dön</span>
          <span className="font-display text-xl tracking-[0.12em]">{room.code.slice(0, 4)} {room.code.slice(4)}</span>
        </Link>
      )}

      <Button variant="primary" onClick={createRoom} disabled={creating} className="deal-in min-h-20 text-xl">
        Oda oluştur
      </Button>

      <form onSubmit={join} className="piece flex flex-col gap-3 p-5">
        <label htmlFor="room-code" className="font-display text-xl font-bold">
          Odaya katıl
        </label>
        <div className="flex gap-3">
          <input
            id="room-code"
            inputMode="numeric"
            autoComplete="off"
            placeholder="8 haneli kod"
            value={code}
            onChange={(e) => setCode(e.target.value.replace(/\D/g, '').slice(0, 8))}
            className="min-h-12 w-0 flex-1 rounded-[10px] border-2 border-ink bg-card px-3.5 font-display text-xl tracking-[0.15em] outline-none placeholder:font-sans placeholder:text-base placeholder:tracking-normal focus-visible:outline-3 focus-visible:outline-offset-0 focus-visible:outline-felt"
          />
          <Button type="submit" disabled={code.length !== 8}>
            Katıl
          </Button>
        </div>
      </form>
    </Shell>
  )
}
