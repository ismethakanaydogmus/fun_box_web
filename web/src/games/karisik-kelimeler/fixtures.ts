import { user } from '../../test/fakes'
import type { FeedRow, KarisikPlayerView, KarisikView } from './types'

export const me = user('ali', 4821)
export const host = user('veli', 1234)
export const ayse = user('ayse', 2222)
export const can = user('can', 3333)

export const players = (totals: Record<string, number> = {}): KarisikPlayerView[] =>
  [host, me, ayse, can].map((u) => ({ user: u, total: totals[u.id] ?? 0, connected: true }))

export function setupView(over: Partial<KarisikView> = {}): KarisikView {
  return {
    stage: 'setup',
    isHost: false,
    isPlayer: false,
    settings: { words: 10 },
    players: [],
    round: 0,
    scrambled: null,
    length: 0,
    hint: null,
    word: null,
    remainingMs: 0,
    cooldownMs: 0,
    feed: [],
    solved: null,
    winners: [],
    ...over,
  }
}

/** Round 3 of 10, "kalem" scrambled; ayse and I guessed wrong. */
export const feed: FeedRow[] = [
  { id: 1, user: ayse.id, text: 'kelam', correct: false, points: 0 },
  { id: 2, user: me.id, text: 'Lekam', correct: false, points: 0 },
]

export function playingView(over: Partial<KarisikView> = {}): KarisikView {
  return setupView({
    stage: 'playing',
    isPlayer: true,
    players: players({ [ayse.id]: 12, [me.id]: 7, [host.id]: 7 }),
    round: 3,
    scrambled: 'lemka',
    length: 5,
    remainingMs: 45_000,
    feed,
    ...over,
  })
}

/** Ayse got "kalem" before the hint: +5. */
export function roundOverView(over: Partial<KarisikView> = {}): KarisikView {
  return playingView({
    stage: 'roundOver',
    remainingMs: 0,
    word: 'kalem',
    players: players({ [ayse.id]: 17, [me.id]: 7, [host.id]: 7 }),
    feed: [...feed, { id: 3, user: ayse.id, text: 'Kalem', correct: true, points: 5 }],
    solved: { user: ayse.id, points: 5 },
    ...over,
  })
}

export function finishedView(over: Partial<KarisikView> = {}): KarisikView {
  return roundOverView({ stage: 'finished', round: 10, feed: [], solved: null, winners: [ayse.id], ...over })
}
