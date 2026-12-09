import type { CardView } from './types'

/** The Tabu card: the word on top, the five forbidden words below. Teammates get the same shape, all masked. */
export function TabuCard({ card }: { card: CardView }) {
  return (
    <article className="piece deal-in flex flex-col overflow-hidden">
      <h2 className="bg-brick px-5 py-6 text-center font-display text-4xl font-black break-words text-card">{card.word}</h2>
      <ul aria-label="Yasaklı kelimeler" className="flex flex-col divide-y-2 divide-ink/10 px-5 py-1">
        {card.forbidden.map((f, i) => (
          <li key={i} className="py-2.5 text-center text-xl font-semibold">
            {f}
          </li>
        ))}
      </ul>
    </article>
  )
}
