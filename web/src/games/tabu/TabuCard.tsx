import type { CardView } from './types'

/** Font size by the longest single word, so a word wraps between words but never breaks in the middle on a phone. */
function wordSize(word: string) {
  const longest = Math.max(...word.split(/\s+/).map((w) => w.length))
  return longest <= 9 ? 'text-4xl' : longest <= 13 ? 'text-3xl' : 'text-2xl'
}

/** The Tabu card: the word on top, the five forbidden words below. Teammates get the same shape, all masked. */
export function TabuCard({ card }: { card: CardView }) {
  return (
    <article className="piece deal-in flex flex-col overflow-hidden">
      <h2 className={`bg-brick px-4 py-6 text-center font-display ${wordSize(card.word)} font-black break-words text-card`}>{card.word}</h2>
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
