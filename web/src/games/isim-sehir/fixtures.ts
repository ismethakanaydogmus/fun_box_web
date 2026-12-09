import { user } from '../../test/fakes'
import type { CategoryBoard, IsimSehirView } from './types'

export const me = user('ali', 4821)
export const host = user('veli', 1234)
export const ayse = user('ayse', 2222)

export function setupView(over: Partial<IsimSehirView> = {}): IsimSehirView {
  return {
    stage: 'setup',
    isHost: false,
    isPlayer: false,
    settings: { categories: ['isim', 'sehir', 'ulke', 'hayvan', 'bitki', 'esya'], rounds: 5, seconds: 90, hardLetters: [] },
    players: [],
    round: 0,
    letter: null,
    remainingMs: 0,
    final: false,
    mine: {},
    filled: {},
    board: null,
    finished: [],
    winners: [],
    ...over,
  }
}

const players = () => [
  { user: host, total: 20, roundPoints: 0, connected: true },
  { user: me, total: 15, roundPoints: 0, connected: true },
  { user: ayse, total: 5, roundPoints: 0, connected: true },
]

export function writingView(over: Partial<IsimSehirView> = {}): IsimSehirView {
  return setupView({
    stage: 'writing',
    isPlayer: true,
    settings: { categories: ['isim', 'sehir', 'ulke'], rounds: 5, seconds: 90, hardLetters: [] },
    players: players(),
    round: 2,
    letter: 'K',
    remainingMs: 60_000,
    filled: { [host.id]: 2, [me.id]: 0, [ayse.id]: 3 },
    ...over,
  })
}

export function board(): CategoryBoard[] {
  return [
    {
      category: 'isim',
      rows: [
        { user: host.id, text: 'Kerem', valid: true, same: 2, points: 5 },
        { user: me.id, text: 'kerem', valid: true, same: 2, points: null },
        { user: ayse.id, text: 'Kaan', valid: true, same: 1, points: null },
      ],
    },
    {
      category: 'sehir',
      rows: [
        { user: host.id, text: 'Konya', valid: true, same: 1, points: 10 },
        { user: me.id, text: 'Kars', valid: true, same: 1, points: null },
        { user: ayse.id, text: null, valid: false, same: 0, points: 0 },
      ],
    },
    {
      category: 'ulke',
      rows: [
        { user: host.id, text: 'Kenya', valid: true, same: 1, points: null },
        { user: me.id, text: 'Almanya', valid: false, same: 1, points: 0 },
        { user: ayse.id, text: 'Katar', valid: true, same: 1, points: null },
      ],
    },
  ]
}

export function scoringView(over: Partial<IsimSehirView> = {}): IsimSehirView {
  return writingView({ stage: 'scoring', remainingMs: 45_000, filled: {}, board: board(), ...over })
}

export function resultView(over: Partial<IsimSehirView> = {}): IsimSehirView {
  return scoringView({
    stage: 'result',
    remainingMs: 0,
    players: [
      { user: host, total: 35, roundPoints: 15, connected: true },
      { user: me, total: 25, roundPoints: 10, connected: true },
      { user: ayse, total: 15, roundPoints: 10, connected: true },
    ],
    ...over,
  })
}
