import { useState } from 'react'
import { useAuth } from '../../lib/auth'
import type { UserDto } from '../../lib/types'
import { Avatar } from '../../ui/Avatar'
import { Button } from '../../ui/Button'
import { Sheet } from '../../ui/Sheet'
import { useGameAction } from '../useGameAction'
import { colorOf, GOAL_DEFAULTS, goalLabel, MAX_TEAMS, TEAM_COLORS, TURN_SECONDS, type TabuSettings, type TabuView } from './types'

/** First stage of a Tabu game: everyone picks a team, the host names and colors teams, sets the rules and starts. */
export function TabuSetup({ view }: { view: TabuView }) {
  const act = useGameAction()
  const { user } = useAuth()
  const [editing, setEditing] = useState<number | null>(null)
  const [moving, setMoving] = useState<UserDto | null>(null)
  const [settingsOpen, setSettingsOpen] = useState(false)
  const s = view.settings
  const myTeam = view.teams.findIndex((t) => t.players.some((p) => p.id === user?.id))

  return (
    <div className="flex flex-col gap-6">
      <section className="flex flex-col gap-2">
        <h2 className="text-2xl font-bold">Takımları kur</h2>
        <p className="text-ink-soft">Takımını seç. Her takımda en az 2 kişi olmalı.</p>
      </section>

      <div className="flex flex-col gap-4">
        {view.teams.map((team, i) => {
          const c = colorOf(team)
          return (
            <section key={i} aria-label={team.name} className="piece overflow-hidden">
              <header className={`flex items-center gap-3 px-4 py-3 ${c.bg} ${c.text}`}>
                <h3 className="flex-1 font-display text-xl font-bold">{team.name}</h3>
                <span className="text-sm tabular-nums">{team.players.length} kişi</span>
                {view.isHost && (
                  <button
                    type="button"
                    aria-label="Takımı düzenle"
                    onClick={() => setEditing(i)}
                    className="rounded-full border-2 border-current px-3 py-1 text-sm font-semibold"
                  >
                    Düzenle
                  </button>
                )}
              </header>
              <div className="flex flex-col gap-2 p-3">
                {team.players.length === 0 ? (
                  <p className="px-1 text-sm text-ink-soft">Henüz kimse yok.</p>
                ) : (
                  <ul className="flex flex-col gap-1">
                    {team.players.map((p) => (
                      <li key={p.id}>
                        <PlayerRow player={p} me={p.id === user?.id} onPick={view.isHost ? () => setMoving(p) : undefined} />
                      </li>
                    ))}
                  </ul>
                )}
                {myTeam !== i && (
                  <Button className="min-h-10 text-sm" onClick={() => act('joinTeam', { team: i })}>
                    Bu takıma geç
                  </Button>
                )}
              </div>
            </section>
          )
        })}
      </div>

      {view.unassigned.length > 0 && (
        <section aria-label="Takım seçmeyenler" className="flex flex-col gap-2">
          <h3 className="text-lg font-bold">Takım seçmeyenler</h3>
          <ul className="flex flex-col gap-1">
            {view.unassigned.map((p) => (
              <li key={p.id}>
                <PlayerRow player={p} me={p.id === user?.id} onPick={view.isHost ? () => setMoving(p) : undefined} />
              </li>
            ))}
          </ul>
          <p className="text-sm text-ink-soft">Takım seçmeyenler bu oyunu izler.</p>
        </section>
      )}

      <section className="flex flex-col gap-3">
        <p className="text-ink-soft">
          Tur {s.turnSeconds} sn, {s.passes} pas, {goalLabel(s)}
        </p>
        {view.isHost && (
          <div className="grid grid-cols-2 gap-2">
            <Button className="min-h-10 text-sm" onClick={() => setSettingsOpen(true)}>
              Ayarlar
            </Button>
            <Button className="min-h-10 text-sm" onClick={() => act('randomize')}>
              Rastgele dağıt
            </Button>
            <Button className="col-span-2 min-h-10 text-sm" disabled={view.teams.length >= MAX_TEAMS} onClick={() => act('addTeam')}>
              Takım ekle
            </Button>
          </div>
        )}
      </section>

      {view.isHost ? (
        <Button variant="primary" className="sticky bottom-4" onClick={() => act('begin')}>
          Oyunu başlat
        </Button>
      ) : (
        <p className="text-center text-sm text-ink-soft">Oda sahibi başlatınca oyun başlar.</p>
      )}

      {editing !== null && view.teams[editing] && (
        <TeamSheet view={view} index={editing} onClose={() => setEditing(null)} />
      )}
      {moving && (
        <Sheet title={moving.username} onClose={() => setMoving(null)}>
          <p className="text-ink-soft">Hangi takıma geçsin?</p>
          {view.teams.map((t, i) => (
            <Button
              key={i}
              className="justify-start"
              disabled={t.players.some((p) => p.id === moving.id)}
              onClick={async () => {
                if (await act('moveTeam', { user: moving.id, team: i })) setMoving(null)
              }}
            >
              <span aria-hidden className={`size-4 rounded-full border-2 border-ink ${colorOf(t).bg}`} />
              {t.name}
            </Button>
          ))}
        </Sheet>
      )}
      {settingsOpen && <SettingsSheet initial={s} onClose={() => setSettingsOpen(false)} />}
    </div>
  )
}

function PlayerRow({ player, me, onPick }: { player: UserDto; me: boolean; onPick?: () => void }) {
  const body = (
    <>
      <Avatar user={player} size={32} />
      <span className="font-semibold">{player.username}</span>
      {me && <span className="text-ink-soft">(sen)</span>}
    </>
  )
  if (!onPick) return <div className="flex items-center gap-3 p-1">{body}</div>
  return (
    <button type="button" onClick={onPick} className="flex w-full items-center gap-3 rounded-[10px] p-1 text-left hover:bg-paper">
      {body}
    </button>
  )
}

function TeamSheet({ view, index, onClose }: { view: TabuView; index: number; onClose: () => void }) {
  const act = useGameAction()
  const team = view.teams[index]
  const [name, setName] = useState(team.name)
  return (
    <Sheet title={team.name} onClose={onClose}>
      <form
        className="flex gap-2"
        onSubmit={(e) => {
          e.preventDefault()
          act('renameTeam', { team: index, name })
        }}
      >
        <label className="flex min-w-0 flex-1 flex-col gap-1 text-sm font-semibold">
          Takım adı
          <input
            value={name}
            maxLength={16}
            onChange={(e) => setName(e.target.value)}
            className="w-full rounded-[10px] border-2 border-ink bg-card px-3 py-2 text-base font-normal"
          />
        </label>
        <Button type="submit" className="shrink-0 self-end px-4 whitespace-nowrap">
          Adı kaydet
        </Button>
      </form>
      <div className="flex flex-col gap-2">
        <span className="text-sm font-semibold">Renk</span>
        <div className="flex flex-wrap gap-3">
          {Object.entries(TEAM_COLORS).map(([key, c]) => {
            const taken = view.teams.some((t, i) => i !== index && t.color === key)
            return (
              <button
                key={key}
                type="button"
                aria-label={c.name}
                aria-pressed={team.color === key}
                disabled={taken}
                onClick={() => act('colorTeam', { team: index, color: key })}
                className={`size-11 rounded-full border-2 border-ink ${c.bg} aria-pressed:ring-4 aria-pressed:ring-ink/30 disabled:opacity-25`}
              />
            )
          })}
        </div>
      </div>
      {view.teams.length > 2 && (
        <Button
          variant="danger"
          onClick={async () => {
            if (await act('removeTeam', { team: index })) onClose()
          }}
        >
          Takımı çıkar
        </Button>
      )}
    </Sheet>
  )
}

function Stepper({ label, value, min, max, step, unit, onChange }: {
  label: string; value: number; min: number; max: number; step: number; unit: string; onChange: (v: number) => void
}) {
  return (
    <div className="flex items-center gap-3">
      <Button className="size-11 px-0" aria-label={`${label} azalt`} disabled={value <= min} onClick={() => onChange(Math.max(min, value - step))}>
        −
      </Button>
      <span className="min-w-20 text-center text-lg font-semibold tabular-nums">
        {value} {unit}
      </span>
      <Button className="size-11 px-0" aria-label={`${label} artır`} disabled={value >= max} onClick={() => onChange(Math.min(max, value + step))}>
        +
      </Button>
    </div>
  )
}

function Choice({ pressed, onClick, children }: { pressed: boolean; onClick: () => void; children: string }) {
  return (
    <Button aria-pressed={pressed} className={`min-h-10 px-3 text-sm ${pressed ? 'bg-ink! text-card!' : ''}`} onClick={onClick}>
      {children}
    </Button>
  )
}

function SettingsSheet({ initial, onClose }: { initial: TabuSettings; onClose: () => void }) {
  const act = useGameAction()
  const [s, setS] = useState(initial)
  const set = (over: Partial<TabuSettings>) => setS((x) => ({ ...x, ...over }))
  return (
    <Sheet title="Ayarlar" onClose={onClose}>
      <fieldset className="flex flex-col gap-2">
        <legend className="mb-2 font-semibold">Anlatım süresi</legend>
        <div className="flex flex-wrap gap-2">
          {TURN_SECONDS.map((n) => (
            <Choice key={n} pressed={s.turnSeconds === n} onClick={() => set({ turnSeconds: n })}>
              {`${n} sn`}
            </Choice>
          ))}
        </div>
      </fieldset>
      <fieldset className="flex flex-col gap-2">
        <legend className="mb-2 font-semibold">Pas hakkı</legend>
        <Stepper label="Pas hakkını" value={s.passes} min={0} max={5} step={1} unit="pas" onChange={(passes) => set({ passes })} />
      </fieldset>
      <fieldset className="flex flex-col gap-2">
        <legend className="mb-2 font-semibold">Oyun ne zaman biter?</legend>
        <div className="flex gap-2">
          <Choice pressed={s.goal === 'score'} onClick={() => set({ goal: 'score', target: GOAL_DEFAULTS.score })}>
            Hedef puan
          </Choice>
          <Choice pressed={s.goal === 'rounds'} onClick={() => set({ goal: 'rounds', target: GOAL_DEFAULTS.rounds })}>
            Tur sayısı
          </Choice>
        </div>
        {s.goal === 'score' ? (
          <Stepper label="Hedefi" value={s.target} min={10} max={100} step={5} unit="puan" onChange={(target) => set({ target })} />
        ) : (
          <Stepper label="Hedefi" value={s.target} min={1} max={20} step={1} unit="tur" onChange={(target) => set({ target })} />
        )}
      </fieldset>
      <Button
        variant="primary"
        onClick={async () => {
          if (await act('settings', s)) onClose()
        }}
      >
        Kaydet
      </Button>
    </Sheet>
  )
}
