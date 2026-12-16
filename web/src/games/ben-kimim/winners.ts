import type { BkSeat } from './types'

/** Who has the most points; more than one on a tie, none when nobody scored. */
export const winnersOf = (seats: BkSeat[]) => {
  const top = Math.max(0, ...seats.map((s) => s.total))
  return top === 0 ? [] : seats.filter((s) => s.total === top).map((s) => s.user.id)
}
