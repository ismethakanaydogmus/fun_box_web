import { user } from '../../test/fakes'
import type { TicketDto, TombalaView } from './types'

export const ticket: TicketDto = {
  rows: [
    [3, 0, 21, 0, 45, 0, 63, 0, 81],
    [0, 14, 0, 33, 47, 0, 0, 72, 88],
    [7, 0, 25, 0, 0, 56, 68, 0, 90],
  ],
}

export const me = user('ali', 4821)
export const host = user('veli', 1234)

export function setupView(over: Partial<TombalaView> = {}): TombalaView {
  return { stage: 'setup', isHost: false, myCards: [ticket], counts: [{ user: me, cards: 1 }], maxCards: 6, drawing: null, ...over }
}
