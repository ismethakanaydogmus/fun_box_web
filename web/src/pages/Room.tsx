import { useEffect, useState, type ReactNode } from 'react'
import { Link, useNavigate, useParams } from 'react-router'
import { BenKimim } from '../games/ben-kimim/BenKimim'
import { CizGecir } from '../games/ciz-gecir/CizGecir'
import { IsimSehir } from '../games/isim-sehir/IsimSehir'
import { Karisik } from '../games/karisik-kelimeler/Karisik'
import { SonKart } from '../games/son-kart/SonKart'
import { Muhtemel } from '../games/kim-daha-muhtemel/Muhtemel'
import { Tabu } from '../games/tabu/Tabu'
import { Tombala } from '../games/tombala/Tombala'
import { useAuth } from '../lib/auth'
import { useRealtime } from '../lib/realtime'
import type { RoomView, UserDto } from '../lib/types'
import { Avatar } from '../ui/Avatar'
import { Button } from '../ui/Button'
import { InviteSheet } from '../ui/InviteSheet'
import { PlayerSheet } from '../ui/PlayerSheet'
import { Sheet } from '../ui/Sheet'
import { Shell } from '../ui/Shell'
import { useToast } from '../ui/Toast'

type JoinState = 'joining' | 'ok' | 'notFound' | 'full' | 'tooMany' | 'error'

/** `players`: the fewest and most who can play, as each game's rules allow (the room holds up to 20). */
const GAMES: { key: string; name: string; players: [number, number]; blurb: string; ready: boolean }[] = [
  { key: 'tabu', name: 'Tabu', players: [4, 20], blurb: 'Takımlar halinde, yasaklı kelimeleri kullanmadan anlat.', ready: true },
  { key: 'tombala', name: 'Tombala', players: [2, 20], blurb: 'Kartını al, sayılar çekilsin, ilk çinkoyu kap.', ready: true },
  { key: 'isim-sehir', name: 'İsim Şehir', players: [2, 20], blurb: 'Harf çekilir, kategorileri herkesten önce doldur.', ready: true },
  { key: 'kim-daha-muhtemel', name: 'Kim Daha Muhtemel', players: [3, 20], blurb: 'Soruyu oku, en çok kime uyduğunu oyla.', ready: true },
  { key: 'karisik-kelimeler', name: 'Karışık Kelimeler', players: [2, 20], blurb: 'Karışık harflerden kelimeyi ilk sen bul.', ready: true },
  { key: 'son-kart', name: 'Son Kart', players: [2, 10], blurb: 'Renk ya da sayı eşle, elini ilk sen bitir.', ready: true },
  { key: 'ciz-gecir', name: 'Çiz Geçir', players: [3, 20], blurb: 'Yaz, çiz, tahmin et; zincirin sonunda ne çıktığına gül.', ready: true },
  { key: 'ben-kimim', name: 'Ben Kimim', players: [2, 8], blurb: 'Herkes kafandakini görüyor, bir tek sen bilmiyorsun. Sor, ele, bul.', ready: true },
]

/** The game screen for the room's selected game; each game owns everything it shows. */
const GAME_SCREENS: Record<string, (room: RoomView) => ReactNode> = {
  tabu: (room) => <Tabu room={room} />,
  tombala: (room) => <Tombala room={room} />,
  'isim-sehir': (room) => <IsimSehir room={room} />,
  'kim-daha-muhtemel': (room) => <Muhtemel room={room} />,
  'karisik-kelimeler': (room) => <Karisik room={room} />,
  'son-kart': (room) => <SonKart room={room} />,
  'ciz-gecir': (room) => <CizGecir room={room} />,
  'ben-kimim': (room) => <BenKimim room={room} />,
}

/** "2–10" with a person icon, in the game card's top right corner. */
function PlayerCount({ range: [min, max] }: { range: [number, number] }) {
  const text = min === max ? `${min}` : `${min}–${max}`
  return (
    <span
      role="img"
      aria-label={`${text} kişi`}
      className="absolute top-2 right-2 flex items-center gap-0.5 rounded-full border-2 border-current px-1.5 py-px text-xs font-bold tabular-nums"
    >
      <svg aria-hidden viewBox="0 0 16 16" className="size-3.5 fill-current">
        <circle cx="8" cy="4.5" r="3" />
        <path d="M2.5 15c0-3.3 2.5-5.5 5.5-5.5s5.5 2.2 5.5 5.5Z" />
      </svg>
      {text}
    </span>
  )
}

function Ticket({ code }: { code: string }) {
  const toast = useToast()
  async function share() {
    const url = `${location.origin}/oda/${code}`
    if (navigator.share) await navigator.share({ title: 'Fun Box odası', text: `Oda kodu: ${code}`, url }).catch(() => {})
    else {
      await navigator.clipboard?.writeText(code)
      toast('Oda kodu kopyalandı')
    }
  }
  return (
    <button
      onClick={share}
      aria-label={`Oda kodu ${code}, paylaş`}
      className="piece press deal-in relative flex flex-col items-center gap-1 overflow-hidden bg-mustard py-5"
    >
      {/* punched ticket edges */}
      <span aria-hidden className="absolute top-1/2 -left-3 h-6 w-6 -translate-y-1/2 rounded-full border-2 border-ink bg-paper" />
      <span aria-hidden className="absolute top-1/2 -right-3 h-6 w-6 -translate-y-1/2 rounded-full border-2 border-ink bg-paper" />
      <span className="text-sm font-semibold">Oda kodu</span>
      <span className="font-display text-4xl font-black tracking-[0.12em]">
        {code.slice(0, 4)} {code.slice(4)}
      </span>
      <span className="text-xs">Dokun, paylaş</span>
    </button>
  )
}

export default function Room() {
  const { code = '' } = useParams()
  const { user } = useAuth()
  const { room, invoke, status, closedRoom } = useRealtime()
  const navigate = useNavigate()
  const toast = useToast()
  const [join, setJoin] = useState<JoinState>('joining')
  const [inviting, setInviting] = useState(false)
  const [selected, setSelected] = useState<UserDto | null>(null)
  const [confirmEnd, setConfirmEnd] = useState(false)

  useEffect(() => {
    if (status !== 'connected') return
    let cancelled = false
    invoke<string>('JoinRoom', code).then(
      (r) => !cancelled && setJoin(r === 'ok' || r === 'full' || r === 'tooMany' ? r : 'notFound'),
      () => !cancelled && setJoin('error'),
    )
    return () => {
      cancelled = true
    }
  }, [code, invoke, status])

  if (closedRoom === code) return <Gone title="Oda kapandı" text="Odada uzun süre kimse kalmadığı için kapandı." />
  if (join === 'notFound') return <Gone title="Oda bulunamadı" text="Kodu kontrol et ya da yeni bir oda oluştur." />
  if (join === 'full') return <Gone title="Oda dolu" text="Bu odada 20 kişi var, daha fazla yer yok." />
  if (join === 'tooMany') return <Gone title="Çok fazla deneme" text="Bir dakika bekleyip tekrar dene." />
  if (join === 'error') return <Gone title="Bağlanılamadı" text="İnternet bağlantını kontrol edip sayfayı yenile." />

  const view = room?.code === code ? room : null
  const me = view?.players.find((p) => p.user.id === user?.id)

  async function leave() {
    await invoke('LeaveRoom').catch(() => {})
    navigate('/')
  }

  async function selectGame(key: string) {
    const ok = await invoke<boolean>('SelectGame', key).catch(() => false)
    if (!ok) toast('Bu oyun yakında geliyor', 'error')
  }

  async function startGame() {
    const result = await invoke<string>('StartGame').catch((e: Error) => e.message)
    if (result !== 'ok') toast(result, 'error')
  }

  async function endGame() {
    setConfirmEnd(false)
    const result = await invoke<string>('EndGame').catch((e: Error) => e.message)
    if (result !== 'ok') toast(result, 'error')
  }

  if (view && view.phase !== 'lobby' && view.selectedGame && GAME_SCREENS[view.selectedGame])
    return (
      <Shell>
        <p className="text-sm text-ink-soft">
          Oda {code.slice(0, 4)} {code.slice(4)}, {view.players.length} kişi
        </p>
        {GAME_SCREENS[view.selectedGame](view)}
        {/* Room controls stay available in every game and every stage of it; the bottom padding keeps them clear of a game's fixed action bar. */}
        <div className="mt-auto flex justify-center gap-6 pb-24 text-sm text-ink-soft">
          {me?.isHost && view.phase === 'playing' && (
            <button type="button" className="underline underline-offset-2" onClick={() => setConfirmEnd(true)}>
              Oyunu bitir
            </button>
          )}
          <button type="button" className="underline underline-offset-2" onClick={leave}>
            Odadan çık
          </button>
        </div>
        {confirmEnd && (
          <Sheet title="Oyunu bitir" onClose={() => setConfirmEnd(false)}>
            <p>Oyun herkes için biter ve lobiye dönülür.</p>
            <Button variant="danger" onClick={endGame}>
              Evet, bitir
            </Button>
          </Sheet>
        )}
      </Shell>
    )

  return (
    <Shell>
      <Ticket code={code} />

      <section className="flex flex-col gap-3">
        <div className="flex items-center justify-between">
          <h2 className="text-xl font-bold">Masadakiler {view && <span className="text-ink-soft">({view.players.length})</span>}</h2>
          <Button className="min-h-10 px-3 text-sm" onClick={() => setInviting(true)}>
            Davet et
          </Button>
        </div>
        <ul aria-label="Oyuncular" className="flex flex-col gap-2">
          {view?.players.map((p) => (
            <li key={p.user.id}>
              <button
                disabled={p.user.id === user?.id}
                onClick={() => setSelected(p.user)}
                className="flex w-full items-center gap-3 rounded-[10px] p-1.5 text-left enabled:hover:bg-card"
              >
                <Avatar user={p.user} size={44} dim={!p.connected} />
                <span className={`flex-1 font-semibold ${p.connected ? '' : 'text-ink-soft'}`}>
                  {p.user.username}
                  {p.user.id === user?.id && <span className="font-normal text-ink-soft"> (sen)</span>}
                  {!p.connected && <span className="block text-xs font-normal">Bağlantısı koptu</span>}
                </span>
                {p.isHost && <span className="rounded-full border-2 border-ink bg-mustard px-2.5 py-0.5 text-xs font-semibold">Oda sahibi</span>}
              </button>
            </li>
          ))}
        </ul>
      </section>

      <section className="flex flex-col gap-3">
        <h2 className="text-xl font-bold">Oyun</h2>
        <div className="grid grid-cols-2 gap-3">
          {GAMES.map((g) => (
            <button
              key={g.key}
              disabled={!me?.isHost}
              onClick={() => selectGame(g.key)}
              className={`piece relative flex flex-col gap-1 p-4 text-left ${view?.selectedGame === g.key ? 'bg-felt text-card' : ''}`}
            >
              <span className="mt-5 font-display text-lg leading-tight font-bold min-[400px]:text-xl">{g.name}</span>
              <span className="text-xs">{g.blurb}</span>
              <PlayerCount range={g.players} />
              {!g.ready && <span className="mt-2 self-start rounded-full border-2 border-current px-2 text-xs font-semibold">Yakında</span>}
            </button>
          ))}
        </div>
        {!me?.isHost && view && <p className="text-xs text-ink-soft">Oyunu oda sahibi seçer.</p>}
        {me?.isHost && view?.selectedGame && (
          <Button variant="primary" onClick={startGame}>
            Oyunu başlat
          </Button>
        )}
      </section>

      <Button variant="danger" className="mt-auto" onClick={leave}>
        Odadan çık
      </Button>

      {inviting && <InviteSheet onClose={() => setInviting(false)} roomPlayerIds={view?.players.map((p) => p.user.id) ?? []} />}
      {selected && <PlayerSheet player={selected} onClose={() => setSelected(null)} />}
    </Shell>
  )
}

function Gone({ title, text }: { title: string; text: string }) {
  return (
    <Shell>
      <section className="flex flex-col items-start gap-3 pt-8">
        <h1 className="text-3xl font-bold">{title}</h1>
        <p className="text-ink-soft">{text}</p>
        <Link to="/" className="piece press bg-felt px-5 py-3 font-semibold text-card">
          Ana sayfaya dön
        </Link>
      </section>
    </Shell>
  )
}
