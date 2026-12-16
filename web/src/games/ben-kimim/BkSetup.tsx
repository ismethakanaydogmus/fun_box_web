import { Button } from '../../ui/Button'
import { useGameAction } from '../useGameAction'
import { Pick } from './parts'
import { HAND_OPTIONS, MAX_SEATS, MIN_PLAYERS, type BkView } from './types'

/** First stage: the host sets the game up and, with a crowd, picks who plays; everyone else watches. */
export function BkSetup({ view }: { view: BkView }) {
  const act = useGameAction()
  const host = view.isHost
  const { hands, chat } = view.settings
  const seated = new Set(view.seated)
  const enough = view.seated.length >= MIN_PLAYERS

  return (
    <div className="flex flex-col gap-6 pb-4">
      <section className="flex flex-col gap-1">
        <h2 className="text-2xl font-bold">Ben Kimim</h2>
        <p className="text-ink-soft">
          Sıran gelince kafandaki kişiyle ilgili ortamdakilere sesli bir evet/hayır sorusu sor. Cevaba göre tahtandan kişileri
          indir. Emin olunca tahmin et; yanlışsa bu elden elenirsin.
        </p>
      </section>

      <fieldset className="flex flex-col gap-2">
        <legend className="mb-2 font-semibold">Kaç el?</legend>
        <div className="grid grid-cols-3 gap-2">
          {HAND_OPTIONS.map((n) => (
            <Pick key={n} pressed={hands === n} disabled={!host} onClick={() => act('settings', { hands: n, chat })}>
              {`${n} el`}
            </Pick>
          ))}
        </div>
      </fieldset>

      <fieldset className="flex flex-col gap-2">
        <legend className="mb-2 font-semibold">Oyun içi yazışma</legend>
        <Pick pressed={chat} disabled={!host} onClick={() => act('settings', { hands, chat: !chat })}>
          Sohbet
        </Pick>
        <p className="text-sm text-ink-soft">Açıkken herkes oyun sırasında kısa mesaj yazabilir.</p>
      </fieldset>

      {host && view.candidates.length > view.seated.length && (
        <section className="flex flex-col gap-2">
          <h3 className="font-semibold">Kimler oynasın?</h3>
          <p className="text-sm text-ink-soft">{`${view.seated.length}/${MAX_SEATS} oynuyor`}</p>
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
          {!enough && <p className="text-center text-sm text-ink-soft">En az {MIN_PLAYERS} kişi gerekli.</p>}
          <Button variant="primary" disabled={!enough} onClick={() => act('begin')}>
            Oyunu başlat
          </Button>
        </div>
      ) : (
        <p className="text-center text-sm text-ink-soft">Oyunu oda sahibi başlatacak.</p>
      )}
    </div>
  )
}
