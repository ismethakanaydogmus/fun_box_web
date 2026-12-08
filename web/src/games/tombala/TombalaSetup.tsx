import { Avatar } from '../../ui/Avatar'
import { Button } from '../../ui/Button'
import { useGameAction } from '../useGameAction'
import { TicketGrid } from './TicketGrid'
import type { TombalaView } from './types'

/** First stage of a Tombala game: everyone takes up to six cards, then the host starts the draw. */
export function TombalaSetup({ view }: { view: TombalaView }) {
  const act = useGameAction()
  const full = view.myCards.length >= view.maxCards
  return (
    <div className="flex flex-col gap-6">
      <section className="flex flex-col gap-3">
        <h2 className="text-2xl font-bold">Kartlarını seç</h2>
        <p className="text-ink-soft">
          İstediğin kadar kart al, beğenmediğini yenile. Oda sahibi çekilişi başlatınca kartlar kilitlenir.
        </p>
        <Button variant="primary" disabled={full} onClick={() => act('addCard')}>
          Kart al
        </Button>
        {full && <p className="text-sm text-ink-soft">En fazla {view.maxCards} kart</p>}
      </section>

      {view.myCards.length > 0 && (
        <ol className="flex flex-col gap-5">
          {view.myCards.map((t, i) => (
            <li key={i} className="deal-in flex flex-col gap-2">
              <TicketGrid ticket={t} />
              <div className="flex gap-2">
                <Button className="min-h-10 flex-1 text-sm" aria-label={`${i + 1}. kartı yenile`} onClick={() => act('renewCard', { index: i })}>
                  Yenile
                </Button>
                <Button className="min-h-10 flex-1 text-sm" aria-label={`${i + 1}. kartı çıkar`} onClick={() => act('removeCard', { index: i })}>
                  Çıkar
                </Button>
              </div>
            </li>
          ))}
        </ol>
      )}

      <section className="flex flex-col gap-2">
        <h3 className="text-lg font-bold">Kart alanlar</h3>
        {view.counts.length === 0 ? (
          <p className="text-ink-soft">Henüz kimse kart almadı.</p>
        ) : (
          <ul className="flex flex-col gap-1.5">
            {view.counts.map((c) => (
              <li key={c.user.id} className="flex items-center gap-3">
                <Avatar user={c.user} size={32} />
                <span className="flex-1 font-semibold">{c.user.username}</span>
                <span className="tabular-nums text-ink-soft">{c.cards} kart</span>
              </li>
            ))}
          </ul>
        )}
      </section>

      {view.isHost ? (
        <Button variant="primary" className="sticky bottom-4" onClick={() => act('begin')}>
          Çekilişi başlat
        </Button>
      ) : (
        <p className="text-center text-sm text-ink-soft">Oda sahibi çekilişi başlatınca oyun başlar.</p>
      )}
    </div>
  )
}
