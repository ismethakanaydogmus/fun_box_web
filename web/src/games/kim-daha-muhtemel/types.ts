import type { UserDto } from '../../lib/types'

export type MuhtemelStage = 'setup' | 'voting' | 'result' | 'finished'

export interface MuhtemelSettings {
  questions: number
  seconds: number
}
export interface MuhtemelPlayerView {
  user: UserDto
  total: number
  roundPoints: number
  connected: boolean
}
export interface Tally {
  user: string
  votes: number
}
/** target === voter is a vote for yourself; null is no vote. */
export interface VoteRow {
  voter: string
  target: string | null
  points: number
}
export interface MuhtemelRoundResult {
  tally: Tally[]
  top: string[]
  votes: VoteRow[]
}
export interface MostLikely {
  user: string
  votes: number
}
export interface MuhtemelView {
  stage: MuhtemelStage
  isHost: boolean
  isPlayer: boolean
  settings: MuhtemelSettings
  players: MuhtemelPlayerView[]
  round: number
  question: string | null
  remainingMs: number
  myVote: string | null
  voted: string[]
  result: MuhtemelRoundResult | null
  winners: string[]
  mostLikely: MostLikely[]
}

export const QUESTION_OPTIONS = [10, 15, 20]
export const SECOND_OPTIONS = [10, 15, 20]
export const MIN_PLAYERS = 3
