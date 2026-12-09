import { Button } from '../../ui/Button'
import { useGameAction } from '../useGameAction'
import { Choice } from './parts'
import {
  CATEGORIES,
  HARD_LETTERS,
  MIN_CATEGORIES,
  ROUND_OPTIONS,
  SECOND_OPTIONS,
  type IsimSehirSettings,
  type IsimSehirView,
} from './types'

const toggle = (list: string[], item: string) => (list.includes(item) ? list.filter((x) => x !== item) : [...list, item])

/** First stage: the host picks categories, rounds, time and hard letters; everyone else watches the choices. */
export function IsimSehirSetup({ view }: { view: IsimSehirView }) {
  const act = useGameAction()
  const s = view.settings
  const host = view.isHost
  const send = (over: Partial<IsimSehirSettings>) => act('settings', { ...s, ...over })

  return (
    <div className="flex flex-col gap-6 pb-4">
      <section className="flex flex-col gap-1">
        <h2 className="text-2xl font-bold">İsim Şehir</h2>
        <p className="text-ink-soft">Her turda bir harf çekilir, kategorileri o harfle doldurursun.</p>
      </section>

      <fieldset className="flex flex-col gap-2">
        <legend className="mb-2 font-semibold">Kategoriler</legend>
        <div className="grid grid-cols-2 gap-2">
          {CATEGORIES.map((c) => {
            const on = s.categories.includes(c.key)
            return (
              <Choice
                key={c.key}
                pressed={on}
                disabled={!host || (on && s.categories.length <= MIN_CATEGORIES)}
                onClick={() => send({ categories: CATEGORIES.map((x) => x.key).filter((k) => toggle(s.categories, c.key).includes(k)) })}
              >
                {c.label}
              </Choice>
            )
          })}
        </div>
        {host && <p className="text-sm text-ink-soft">En az {MIN_CATEGORIES} kategori seçili kalmalı.</p>}
      </fieldset>

      <fieldset className="flex flex-col gap-2">
        <legend className="mb-2 font-semibold">Tur sayısı</legend>
        <div className="grid grid-cols-2 gap-2">
          {ROUND_OPTIONS.map((n) => (
            <Choice key={n} pressed={s.rounds === n} disabled={!host} onClick={() => send({ rounds: n })}>
              {`${n} tur`}
            </Choice>
          ))}
        </div>
      </fieldset>

      <fieldset className="flex flex-col gap-2">
        <legend className="mb-2 font-semibold">Yazma süresi</legend>
        <div className="grid grid-cols-3 gap-2">
          {SECOND_OPTIONS.map((n) => (
            <Choice key={n} pressed={s.seconds === n} disabled={!host} onClick={() => send({ seconds: n })}>
              {`${n} sn`}
            </Choice>
          ))}
        </div>
      </fieldset>

      <fieldset className="flex flex-col gap-2">
        <legend className="mb-2 font-semibold">Zor harfler</legend>
        <div className="grid grid-cols-2 gap-2">
          {HARD_LETTERS.map((l) => (
            <Choice
              key={l}
              pressed={s.hardLetters.includes(l)}
              disabled={!host}
              onClick={() => send({ hardLetters: HARD_LETTERS.filter((x) => toggle(s.hardLetters, l).includes(x)) })}
            >
              {l}
            </Choice>
          ))}
        </div>
        <p className="text-sm text-ink-soft">Seçili olanlar da çekilebilir. Ğ hiç çıkmaz.</p>
      </fieldset>

      {host ? (
        <Button variant="primary" className="sticky bottom-[max(1rem,env(safe-area-inset-bottom))]" onClick={() => act('begin')}>
          Oyunu başlat
        </Button>
      ) : (
        <p className="text-center text-sm text-ink-soft">Oda sahibi ayarlıyor, başlatınca oyun başlar.</p>
      )}
    </div>
  )
}
