import { Button } from '../../ui/Button'
import { useGameAction } from '../useGameAction'
import { Pick } from './parts'
import { MIN_PLAYERS, QUESTION_OPTIONS, SECOND_OPTIONS, type MuhtemelSettings, type MuhtemelView } from './types'

/** First stage: the host picks how many questions and how long to vote; everyone else watches the choices. */
export function MuhtemelSetup({ view, connected }: { view: MuhtemelView; connected: number }) {
  const act = useGameAction()
  const s = view.settings
  const host = view.isHost
  const send = (over: Partial<MuhtemelSettings>) => act('settings', { ...s, ...over })
  const enough = connected >= MIN_PLAYERS

  return (
    <div className="flex flex-col gap-6 pb-4">
      <section className="flex flex-col gap-1">
        <h2 className="text-2xl font-bold">Kim Daha Muhtemel</h2>
        <p className="text-ink-soft">Soru gelir, herkes gizlice en çok kime uyduğunu oylar. Süre bitince oylar açılır.</p>
        <p className="text-sm text-ink-soft">En çok seçilen +2, onu tahmin eden +1. Kendine oy sayılmaz.</p>
      </section>

      <fieldset className="flex flex-col gap-2">
        <legend className="mb-2 font-semibold">Soru sayısı</legend>
        <div className="grid grid-cols-3 gap-2">
          {QUESTION_OPTIONS.map((n) => (
            <Pick key={n} pressed={s.questions === n} disabled={!host} onClick={() => send({ questions: n })}>
              {`${n} soru`}
            </Pick>
          ))}
        </div>
      </fieldset>

      <fieldset className="flex flex-col gap-2">
        <legend className="mb-2 font-semibold">Oylama süresi</legend>
        <div className="grid grid-cols-3 gap-2">
          {SECOND_OPTIONS.map((n) => (
            <Pick key={n} pressed={s.seconds === n} disabled={!host} onClick={() => send({ seconds: n })}>
              {`${n} sn`}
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
