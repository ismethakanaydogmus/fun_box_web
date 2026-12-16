import { useEffect, useState, type FormEvent } from 'react'
import type { UserDto } from '../../lib/types'
import { Button } from '../../ui/Button'
import { Sheet } from '../../ui/Sheet'
import { useGameAction } from '../useGameAction'
import { MAX_CHAT, type BkChat } from './types'


/** The chat button with its unread count; it opens the messages and a box to write in. Nothing when the chat is off. */
export function Chat({ chat, players, meId, room }: { chat: BkChat[] | null; players: UserDto[]; meId?: string; room: string }) {
  const act = useGameAction()
  const key = `bk-chat-seen:${room}`
  const [open, setOpen] = useState(false)
  const [text, setText] = useState('')
  const [seen, setSeen] = useState(() => Number(sessionStorage.getItem(key) ?? 0))
  const lastId = chat?.at(-1)?.id ?? 0

  // A new game in the room counts its messages from 1 again: forget the old game's mark.
  useEffect(() => {
    if (seen <= lastId) return
    sessionStorage.setItem(key, '0')
    // eslint-disable-next-line react/set-state-in-effect -- the mark belongs to a game that is over
    setSeen(0)
  }, [seen, lastId, key])

  if (!chat) return null
  const from = seen > lastId ? 0 : seen
  const unread = open ? 0 : chat.filter((m) => m.id > from && m.user !== meId).length
  const name = (id: string) => players.find((p) => p.id === id)?.username ?? '?'

  function mark() {
    sessionStorage.setItem(key, String(lastId))
    setSeen(lastId)
  }
  function send(e: FormEvent) {
    e.preventDefault()
    const t = text.trim()
    if (!t) return
    void act('chat', { text: t }).then((ok) => ok && setText(''))
  }

  return (
    <>
      <button
        type="button"
        aria-label={unread ? `Sohbet, ${unread} okunmamış` : 'Sohbet'}
        onClick={() => {
          mark()
          setOpen(true)
        }}
        className="piece press relative grid size-12 shrink-0 place-items-center rounded-full bg-card"
      >
        <svg viewBox="0 0 24 24" className="size-6" aria-hidden fill="none" stroke="currentColor" strokeWidth="2" strokeLinejoin="round">
          <path d="M4 5h16v11H9l-5 4z" />
        </svg>
        {unread > 0 && (
          <span className="absolute -top-1 -right-1 min-w-5 rounded-full border-2 border-ink bg-brick px-1 text-center text-xs leading-4 font-bold text-card">
            {unread}
          </span>
        )}
      </button>
      {open && (
        <Sheet
          title="Sohbet"
          onClose={() => {
            mark()
            setOpen(false)
          }}
        >
          <ol role="log" aria-label="Mesajlar" className="flex max-h-[45dvh] flex-col gap-2 overflow-y-auto">
            {chat.length === 0 && <li className="text-sm text-ink-soft">Henüz mesaj yok.</li>}
            {chat.map((m) => (
              <li key={m.id} className={`flex flex-col ${m.user === meId ? 'items-end' : 'items-start'}`}>
                <span className="text-xs font-semibold text-ink-soft">{name(m.user)}</span>
                <span className={`rounded-xl px-3 py-1.5 break-words ${m.user === meId ? 'bg-felt text-card' : 'bg-paper'}`}>{m.text}</span>
              </li>
            ))}
          </ol>
          <form onSubmit={send} className="flex gap-2">
            <input
              aria-label="Mesaj"
              value={text}
              maxLength={MAX_CHAT}
              onChange={(e) => setText(e.target.value)}
              className="min-h-12 min-w-0 flex-1 rounded-[10px] border-2 border-ink bg-card px-3"
              placeholder="Yaz…"
            />
            <Button type="submit" variant="primary">
              Gönder
            </Button>
          </form>
        </Sheet>
      )}
    </>
  )
}
