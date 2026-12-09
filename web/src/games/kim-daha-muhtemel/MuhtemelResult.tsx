import { useState } from 'react'
import { useRealtime } from '../../lib/realtime'
import { Avatar } from '../../ui/Avatar'
import { Button } from '../../ui/Button'
import { useToast } from '../../ui/Toast'
import { useGameAction } from '../useGameAction'
import { useWakeLock } from '../useWakeLock'
import type { MuhtemelView } from './types'

const andList = (names: string[]) =>
  names.length <= 1 ? (names[0] ?? '') : `${names.slice(0, -1).join(', ')} ve ${names[names.length - 1]}`

/** After each question: who was picked, who picked whom, points. After the last: the winner(s). */
export function MuhtemelResult({ view }: { view: MuhtemelView }) {
  const act = useGameAction()
  const { invoke } = useRealtime()
  const toast = useToast()
  useWakeLock(true)
  const [busy, setBusy] = useState(false)
  const finished = view.stage === 'finished'
  const name = (id: string) => view.players.find((p) => p.user.id === id)?.user.username ?? ''
  const profile = (id: string) => view.players.find((p) => p.user.id === id)?.user
  const ranked = [...view.players].sort((a, b) => b.total - a.total)
  const result = view.result
  const last = view.round >= view.settings.questions

  async function toLobby() {
    const r = await invoke<string>('EndGame').catch((e: Error) => e.message)
    if (r !== 'ok') toast(r, 'error')
  }

  const title = finished
    ? view.winners.length === 1
      ? `${name(view.winners[0])} kazandı!`
      : `Berabere: ${andList(view.winners.map(name))}`
    : result && result.top.length > 0
      ? `En muhtemel: ${andList(result.top.map(name))}`
      : 'Kimse seçilmedi'
  const most = view.mostLikely

  return (
    <div className="flex flex-col gap-5 pb-4">
      {!finished && (
        <p className="text-center text-sm text-ink-soft">
          Soru {view.round}/{view.settings.questions}: <span className="text-ink">{view.question}</span>
        </p>
      )}
      <h2 className="deal-in text-center font-display text-3xl font-black text-balance">{title}</h2>

      {finished && most.length > 0 && (
        <p className="text-center font-semibold">
          Oyunun en muhtemeli: {andList(most.map((m) => name(m.user)))} ({most[0].votes} oy)
        </p>
      )}

      {!finished && result && (
        <>
          {result.tally.length > 0 && (
            <div className="piece flex flex-col gap-3 p-4">
              {result.tally.map((t) => {
                const max = result.tally[0].votes
                const top = result.top.includes(t.user)
                const u = profile(t.user)
                return (
                  <div key={t.user} aria-label={`${name(t.user)}: ${t.votes} oy`} className="flex items-center gap-3">
                    {u && <Avatar user={u} size={32} />}
                    <div className="min-w-0 flex-1">
                      <div className="flex justify-between gap-2 text-sm font-semibold">
                        <span className="truncate">{name(t.user)}</span>
                        <span className="tabular-nums">{t.votes} oy</span>
                      </div>
                      <div className="mt-1 h-3 overflow-hidden rounded-full bg-paper">
                        <div className={`h-full rounded-full ${top ? 'bg-brick' : 'bg-sea'}`} style={{ width: `${(t.votes / max) * 100}%` }} />
                      </div>
                    </div>
                  </div>
                )
              })}
            </div>
          )}

          <section className="flex flex-col gap-2">
            <h3 className="font-semibold">Kim kime</h3>
            <ul aria-label="Kim kime" className="flex flex-col gap-1.5">
              {result.votes.map((v) => {
                const target = v.target === null ? null : v.target === v.voter ? 'kendine' : name(v.target)
                const label = target === null ? `${name(v.voter)} · oy vermedi, +${v.points}` : `${name(v.voter)} → ${target}, +${v.points}`
                return (
                  <li key={v.voter} aria-label={label} className="flex items-center gap-2 rounded-lg bg-card/70 px-3 py-2">
                    <span className="min-w-0 flex-1 truncate">
                      <span className="font-semibold">{name(v.voter)}</span>
                      {target === null ? (
                        <span className="text-ink-soft"> · oy vermedi</span>
                      ) : (
                        <>
                          <span className="text-ink-soft"> → </span>
                          <span className={target === 'kendine' ? 'text-ink-soft italic' : 'font-semibold'}>{target}</span>
                        </>
                      )}
                    </span>
                    <span className={`font-bold tabular-nums ${v.points > 0 ? 'text-felt' : 'text-ink-soft'}`}>+{v.points}</span>
                  </li>
                )
              })}
            </ul>
          </section>
        </>
      )}

      <section className="flex flex-col gap-2">
        {!finished && <h3 className="font-semibold">Sıralama</h3>}
        <ol aria-label="Sıralama" className="flex flex-col gap-2">
          {ranked.map((p) => {
            const won = finished && view.winners.includes(p.user.id)
            const place = 1 + ranked.filter((o) => o.total > p.total).length
            return (
              <li
                key={p.user.id}
                aria-label={`${place}. ${p.user.username}, ${p.total} puan`}
                className={`piece flex items-center gap-3 p-3 ${won ? 'bg-mustard' : ''}`}
              >
                <span className="w-6 text-center font-display text-xl font-black">{place}</span>
                <span className="min-w-0 flex-1 truncate font-semibold">{p.user.username}</span>
                <span className="w-12 text-right font-display text-2xl font-black tabular-nums">{p.total}</span>
              </li>
            )
          })}
        </ol>
      </section>

      {view.isHost ? (
        <Button
          variant="primary"
          className="sticky bottom-[max(1rem,env(safe-area-inset-bottom))]"
          disabled={busy}
          onClick={async () => {
            setBusy(true)
            try {
              await (finished ? toLobby() : act('next', { round: view.round }))
            } finally {
              setBusy(false)
            }
          }}
        >
          {finished ? 'Lobiye dön' : last ? 'Sonuçları gör' : 'Sonraki soru'}
        </Button>
      ) : (
        <p className="text-center text-sm text-ink-soft">
          {finished ? 'Oda sahibi lobiye dönünce yeni oyun seçilir.' : 'Oda sahibi sonraki soruya geçecek.'}
        </p>
      )}
    </div>
  )
}
