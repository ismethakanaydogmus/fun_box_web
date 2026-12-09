import { user } from '../../test/fakes'
import type { MuhtemelPlayerView, MuhtemelRoundResult, MuhtemelView } from './types'

export const me = user('ali', 4821)
export const host = user('veli', 1234)
export const ayse = user('ayse', 2222)
export const can = user('can', 3333)

export function setupView(over: Partial<MuhtemelView> = {}): MuhtemelView {
  return {
    stage: 'setup',
    isHost: false,
    isPlayer: false,
    settings: { questions: 10, seconds: 10 },
    players: [],
    round: 0,
    question: null,
    remainingMs: 0,
    myVote: null,
    voted: [],
    result: null,
    winners: [],
    mostLikely: [],
    ...over,
  }
}

export const players = (points: Record<string, [number, number]> = {}): MuhtemelPlayerView[] =>
  [host, me, ayse, can].map((u) => ({
    user: u,
    total: points[u.id]?.[0] ?? 0,
    roundPoints: points[u.id]?.[1] ?? 0,
    connected: true,
  }))

export function votingView(over: Partial<MuhtemelView> = {}): MuhtemelView {
  return setupView({
    stage: 'voting',
    isPlayer: true,
    players: players(),
    round: 1,
    question: 'Kim tatile gidip pasaportunu otelde unutur?',
    remainingMs: 10_000,
    ...over,
  })
}

/** host→ayse, me→ayse, ayse→ayse (self), can: no vote. Ayşe top with 2 from others. */
export const result: MuhtemelRoundResult = {
  tally: [{ user: ayse.id, votes: 2 }],
  top: [ayse.id],
  votes: [
    { voter: host.id, target: ayse.id, points: 1 },
    { voter: me.id, target: ayse.id, points: 1 },
    { voter: ayse.id, target: ayse.id, points: 3 },
    { voter: can.id, target: null, points: 0 },
  ],
}

export function resultView(over: Partial<MuhtemelView> = {}): MuhtemelView {
  return votingView({
    stage: 'result',
    remainingMs: 0,
    result,
    players: players({ [host.id]: [1, 1], [me.id]: [1, 1], [ayse.id]: [3, 3], [can.id]: [0, 0] }),
    ...over,
  })
}
