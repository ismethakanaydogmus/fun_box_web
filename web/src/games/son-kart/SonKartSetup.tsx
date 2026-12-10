import { Button } from '../../ui/Button'
import { useGameAction } from '../useGameAction'
import { Pick } from './parts'
import { MAX_SEATS, MIN_PLAYERS, TARGET_OPTIONS, type SonKartView } from './types'

const targetLabel = (t: number) => (t === 0 ? 'Tek el' : `${t} puan`)

/** First stage: the host sets the game up and, with a crowd, picks who sits; everyone else watches. */
export function SonKartSetup({ view }: { view: SonKartView }) {
  const act = useGameAction()
  const host = view.isHost
  const { target, stacking } = view.settings
  const seated = new Set(view.seats.map((s) => s.user.id))
  const enough = view.seats.length >= MIN_PLAYERS

  return (
    <div className="flex flex-col gap-6 pb-4">
      <section className="flex flex-col gap-1">
        <h2 className="text-2xl font-bold">Son Kart</h2>
        <p className="text-ink-soft">
          Ortadaki kartla rengi ya da sayıyı eşle, elini ilk sen bitir. Tek kartın kalınca Son kart! demeyi unutma.
        </p>
      </section>

      <fieldset className="flex flex-col gap-2">
        <legend className="mb-2 font-semibold">Oyun sonu</legend>
        <div className="grid grid-cols-2 gap-2">
          {TARGET_OPTIONS.map((t) => (
            <Pick key={t} pressed={target === t} disabled={!host} onClick={() => act('settings', { target: t, stacking })}>
              {targetLabel(t)}
            </Pick>
          ))}
        </div>
      </fieldset>

      <fieldset className="flex flex-col gap-2">
        <legend className="mb-2 font-semibold">Ceza kartları</legend>
        <Pick pressed={stacking} disabled={!host} onClick={() => act('settings', { target, stacking: !stacking })}>
          Üst üste koyma
        </Pick>
        <p className="text-sm text-ink-soft">Açıkken +2 ya da +4 gelen, kendi cezasını üstüne koyup sonrakine aktarabilir.</p>
      </fieldset>

      {host && view.candidates.length > view.seats.length && (
        <section className="flex flex-col gap-2">
          <h3 className="font-semibold">Kimler oynasın?</h3>
          <p className="text-sm text-ink-soft">{`${view.seats.length}/${MAX_SEATS} oturuyor`}</p>
          <ul aria-label="Oyuncular" className="grid grid-cols-2 gap-2">
            {view.candidates.map((u) => {
              const on = seated.has(u.id)
              return (
                <li key={u.id}>
                  <Pick pressed={on} onClick={() => act('seat', { user: u.id, seated: !on })}>
                    {u.username}
                  </Pick>
                </li>
              )
            })}
          </ul>
        </section>
      )}

      {host ? (
        <div className="sticky bottom-[max(1rem,env(safe-area-inset-bottom))] flex flex-col gap-2">
          {!enough && <p className="text-center text-sm text-ink-soft">En az {MIN_PLAYERS} oyuncu gerekli</p>}
          <Button variant="primary" disabled={!enough} onClick={() => act('begin')}>
            Oyunu başlat
          </Button>
        </div>
      ) : (
        <p className="text-center text-sm text-ink-soft">Oda sahibi ayarlıyor, başlatınca oyun başlar.</p>
      )}
    </div>
  )
}
