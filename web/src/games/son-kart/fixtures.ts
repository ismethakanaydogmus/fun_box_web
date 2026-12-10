import { user } from '../../test/fakes'
import type { Card, CardColor, CardKind, SeatView, SonKartView } from './types'

export const me = user('ali', 4821)
export const host = user('veli', 1234)
export const ayse = user('ayse', 2222)
export const can = user('can', 3333)

let nextId = 500
export const card = (color: CardColor | null, kind: CardKind = 'sayi', number = 0, id = nextId++): Card => ({ id, color, kind, number })

export const seats = (over: Partial<Record<string, Partial<SeatView>>> = {}): SeatView[] =>
  [host, me, ayse, can].map((u) => ({ user: u, cards: 7, total: 0, connected: true, lastCard: false, ...over[u.id] }))

export function setupView(over: Partial<SonKartView> = {}): SonKartView {
  return {
    stage: 'setup',
    isHost: false,
    isPlayer: true,
    settings: { target: 300, stacking: true },
    seats: seats(),
    hand: [],
    playable: [],
    top: null,
    under: [],
    color: null,
    direction: 1,
    turnUser: null,
    handNo: 0,
    turn: 0,
    remainingMs: 0,
    penalty: 0,
    drawn: null,
    catchable: null,
    drawPile: 0,
    lastMove: null,
    result: null,
    winners: [],
    candidates: [host, me, ayse, can],
    ...over,
  }
}

/** My hand: Çuha 3, Çuha Atla, Hardal 5, Mürdüm 9, Renk — on a Çuha 5; I may play all but Mürdüm 9. */
export const myHand: Card[] = [
  card('cuha', 'sayi', 3, 1),
  card('cuha', 'atla', 0, 2),
  card('hardal', 'sayi', 5, 3),
  card('murdum', 'sayi', 9, 4),
  card(null, 'renk', 0, 5),
]
export const top = card('cuha', 'sayi', 5, 90)

/** Hand 1, my turn, 45 s left. */
export function tableView(over: Partial<SonKartView> = {}): SonKartView {
  return setupView({
    stage: 'playing',
    seats: seats({ [me.id]: { cards: 5 }, [ayse.id]: { cards: 1, lastCard: true } }),
    hand: myHand,
    playable: [1, 2, 3, 5],
    top,
    under: [card('cuha', 'sayi', 8, 91)],
    color: 'cuha',
    turnUser: me.id,
    handNo: 1,
    turn: 6,
    remainingMs: 45_000,
    drawPile: 70,
    candidates: [],
    ...over,
  })
}

/** Ayşe's turn. */
export const waitingView = (over: Partial<SonKartView> = {}) => tableView({ turnUser: ayse.id, playable: [], ...over })

/** Ayşe went out: I held 42 points. */
export function handOverView(over: Partial<SonKartView> = {}): SonKartView {
  return tableView({
    stage: 'handOver',
    turnUser: null,
    remainingMs: 0,
    playable: [],
    seats: seats({ [ayse.id]: { cards: 0, total: 42 }, [me.id]: { cards: 3 } }),
    result: {
      winner: ayse.id,
      points: 42,
      hands: [
        { user: host.id, cards: [], points: 0 },
        { user: me.id, cards: [card('kiremit', 'sayi', 7), card('hardal', 'atla'), card(null, 'renk')], points: 42 },
        { user: ayse.id, cards: [], points: 0 },
        { user: can.id, cards: [], points: 0 },
      ],
    },
    ...over,
  })
}

export function finishedView(over: Partial<SonKartView> = {}): SonKartView {
  return handOverView({
    stage: 'finished',
    seats: seats({ [ayse.id]: { total: 312 }, [me.id]: { total: 140 }, [can.id]: { total: 140 } }),
    winners: [ayse.id],
    ...over,
  })
}
