import { user } from '../../test/fakes'
import type { TabuView, TurnSummary, TurnView } from './types'

export const me = user('ali', 4821)
export const host = user('veli', 1234)
export const ayse = user('ayse', 2222)
export const mert = user('mert', 3333)

export function setupView(over: Partial<TabuView> = {}): TabuView {
  return {
    stage: 'setup',
    isHost: false,
    teams: [
      { name: 'Takım 1', color: 'brick', players: [host], score: 0 },
      { name: 'Takım 2', color: 'felt', players: [ayse], score: 0 },
    ],
    unassigned: [me, mert],
    settings: { turnSeconds: 60, passes: 3, goal: 'score', target: 30 },
    round: 0,
    turn: null,
    ready: null,
    finished: null,
    ...over,
  }
}

const playing = (over: Partial<TabuView>): TabuView =>
  setupView({
    teams: [
      { name: 'Kartallar', color: 'brick', players: [host, me], score: 4 },
      { name: 'Aslanlar', color: 'sea', players: [ayse, mert], score: 2 },
    ],
    unassigned: [],
    round: 1,
    ...over,
  })

export function turnView(over: Partial<TurnView> = {}, view: Partial<TabuView> = {}): TabuView {
  return playing({
    stage: 'turn',
    turn: {
      narrator: me,
      team: 0,
      role: 'narrator',
      card: { word: 'Buzdolabı', forbidden: ['Soğuk', 'Mutfak', 'Yiyecek', 'Dondurucu', 'Saklamak'] },
      seq: 3,
      remainingMs: 42_000,
      paused: false,
      passesLeft: 2,
      correct: 1,
      passed: 1,
      taboo: 0,
      ...over,
    },
    ...view,
  })
}

export const summary: TurnSummary = {
  narrator: me,
  team: 0,
  correct: ['Mantı', 'Simit'],
  passed: ['Volkan'],
  taboo: ['Arı'],
  timedOut: 'Penguen',
  points: 1,
}

export function readyView(isMe = false, last: TurnSummary | null = summary, view: Partial<TabuView> = {}): TabuView {
  return playing({ stage: 'ready', ready: { narrator: ayse, team: 1, isMe, last }, ...view })
}

export function finishedView(winners: number[], view: Partial<TabuView> = {}): TabuView {
  return playing({ stage: 'finished', finished: { winners, last: summary }, ...view })
}
