import { user } from '../../test/fakes'
import type { BkSeat, BkView } from './types'

export const me = user('mert', 4821)
export const ayse = user('ayse', 2222)
export const ali = user('ali', 3333)

export const board = Array.from({ length: 24 }, (_, i) => `b${String(i + 1).padStart(2, '0')}`)

/** Ayşe has Zeynep (b01) on her head, Ali has Mehmet (b02); mine is hidden. */
export const bkSeats = (over: Partial<Record<string, Partial<BkSeat>>> = {}): BkSeat[] =>
  [
    { user: me, avatar: null },
    { user: ayse, avatar: 'b01' },
    { user: ali, avatar: 'b02' },
  ].map((s) => ({ ...s, status: 'playing', questions: 0, handPoints: 0, total: 0, connected: true, ...over[s.user.id] }))

export function setupView(over: Partial<BkView> = {}): BkView {
  return {
    stage: 'setup',
    isHost: true,
    isPlayer: true,
    settings: { hands: 5, chat: true },
    candidates: [me, ayse, ali],
    seated: [me.id, ayse.id, ali.id],
    hand: 0,
    board: [],
    seats: [],
    turnUser: null,
    turn: 0,
    remainingMs: null,
    down: [],
    guess: null,
    lastResult: null,
    chat: [],
    ...over,
  }
}

/** Hand 1 of 5, Ayşe's turn with 120 s left. */
export function playingView(over: Partial<BkView> = {}): BkView {
  return setupView({
    stage: 'playing',
    candidates: [],
    hand: 1,
    board,
    seats: bkSeats({ [ayse.id]: { questions: 1 } }),
    turnUser: ayse.id,
    turn: 1,
    remainingMs: 120_000,
    ...over,
  })
}

export const myTurnView = (over: Partial<BkView> = {}) =>
  playingView({ turnUser: me.id, turn: 2, seats: bkSeats({ [me.id]: { questions: 1 }, [ayse.id]: { questions: 1 } }), ...over })

/** Ayşe guessed Mustafa (b06); nobody knows yet. */
export const suspenseView = (over: Partial<BkView> = {}) =>
  playingView({ remainingMs: null, guess: { user: ayse.id, avatar: 'b06', remainingMs: 2_000 }, ...over })

/** Ali found Mehmet with 2 questions (+10), Ayşe guessed wrong, I (Elif, b03) was still guessing. */
export const handOverView = (over: Partial<BkView> = {}) =>
  playingView({
    stage: 'handOver',
    turnUser: null,
    remainingMs: null,
    seats: bkSeats({
      [me.id]: { avatar: 'b03', questions: 3, total: 9 },
      [ayse.id]: { status: 'out', questions: 2, total: 4 },
      [ali.id]: { status: 'found', questions: 2, handPoints: 10, total: 18 },
    }),
    ...over,
  })

export const finishedView = (over: Partial<BkView> = {}) => handOverView({ stage: 'finished', hand: 5, ...over })
