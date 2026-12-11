import { Avatar } from '../../ui/Avatar'
import { Button } from '../../ui/Button'
import { useGameAction } from '../useGameAction'
import { Pick } from './parts'
import { stepSeconds } from './timing'
import type { CizView, Length, Pace } from './types'

const PACES: [Pace, string][] = [
  ['hizli', 'Hızlı'],
  ['normal', 'Normal'],
  ['yavas', 'Yavaş'],
  ['suresiz', 'Süresiz'],
]
const LENGTHS: [Length, string, string][] = [
  ['tam', 'Tam', 'Herkes her albümde bir kez oynar.'],
  ['kisa', 'Kısa', 'Adım sayısı yarıya iner, en az 3.'],
]

function paceHint(pace: Pace) {
  const write = stepSeconds(pace, 'write')
  if (write === null) return 'Herkes bitirince geçilir; oda sahibi turu bitirebilir.'
  return `Yazma ${write} sn, çizim ${stepSeconds(pace, 'draw')} sn, tahmin ${write} sn`
}

/** First stage: the host sets the pace and the length; everyone sees who will play. */
export function CizSetup({ view }: { view: CizView }) {
  const act = useGameAction()
  const host = view.isHost
  const { pace, length } = view.settings
  const enough = view.candidates.length >= 3

  return (
    <div className="flex flex-col gap-6 pb-4">
      <section className="flex flex-col gap-1">
        <h2 className="text-2xl font-bold">Çiz Geçir</h2>
        <p className="text-ink-soft">
          Bir cümle yaz, sana gelen cümleyi çiz, sana gelen çizimi tahmin et. Sonunda tüm zincirleri birlikte izleyin.
        </p>
      </section>

      <fieldset className="flex flex-col gap-2">
        <legend className="mb-2 font-semibold">Süre</legend>
        <div className="grid grid-cols-2 gap-2">
          {PACES.map(([p, label]) => (
            <Pick key={p} pressed={pace === p} disabled={!host} onClick={() => act('settings', { pace: p, length })}>
              {label}
            </Pick>
          ))}
        </div>
        <p className="text-sm text-ink-soft">{paceHint(pace)}</p>
      </fieldset>

      <fieldset className="flex flex-col gap-2">
        <legend className="mb-2 font-semibold">Tur</legend>
        <div className="grid grid-cols-2 gap-2">
          {LENGTHS.map(([l, label]) => (
            <Pick key={l} pressed={length === l} disabled={!host} onClick={() => act('settings', { pace, length: l })}>
              {label}
            </Pick>
          ))}
        </div>
        <p className="text-sm text-ink-soft">{LENGTHS.find(([l]) => l === length)![2]}</p>
      </fieldset>

      <section className="flex flex-col gap-2">
        <h3 className="font-semibold">{`${view.candidates.length} kişi oynayacak`}</h3>
        <ul aria-label="Oyuncular" className="flex flex-wrap gap-2">
          {view.candidates.map((u) => (
            <li key={u.id} className="flex items-center gap-1.5 rounded-full border-2 border-ink bg-card py-0.5 pr-3 pl-0.5 text-sm">
              <Avatar user={u} size={28} />
              {u.username}
            </li>
          ))}
        </ul>
      </section>

      {host ? (
        <div className="flex flex-col gap-2">
          <Button variant="primary" disabled={!enough} onClick={() => act('begin')}>
            Başlat
          </Button>
          {!enough && <p className="text-center text-sm text-ink-soft">En az 3 kişi gerekli</p>}
        </div>
      ) : (
        <p className="text-center text-ink-soft">Oda sahibi ayarları seçiyor.</p>
      )}
    </div>
  )
}
