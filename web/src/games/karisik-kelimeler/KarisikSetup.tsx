import { Button } from '../../ui/Button'
import { useGameAction } from '../useGameAction'
import { Pick } from './parts'
import { MIN_PLAYERS, WORD_OPTIONS, type KarisikView } from './types'

/** First stage: the host picks how many words; everyone else watches the choice. */
export function KarisikSetup({ view, connected }: { view: KarisikView; connected: number }) {
  const act = useGameAction()
  const host = view.isHost
  const enough = connected >= MIN_PLAYERS

  return (
    <div className="flex flex-col gap-6 pb-4">
      <section className="flex flex-col gap-1">
        <h2 className="text-2xl font-bold">Karışık Kelimeler</h2>
        <p className="text-ink-soft">
          Karışık harflerden kelimeyi bul. İlk bilen, boş kutucuk kadar puan alır. 20 saniye kala ilk harf açılır.
        </p>
      </section>

      <fieldset className="flex flex-col gap-2">
        <legend className="mb-2 font-semibold">Kelime sayısı</legend>
        <div className="grid grid-cols-3 gap-2">
          {WORD_OPTIONS.map((n) => (
            <Pick key={n} pressed={view.settings.words === n} disabled={!host} onClick={() => act('settings', { words: n })}>
              {`${n} kelime`}
            </Pick>
          ))}
        </div>
      </fieldset>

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
