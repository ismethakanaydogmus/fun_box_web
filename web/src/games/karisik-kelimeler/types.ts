import type { UserDto } from '../../lib/types'

export type KarisikStage = 'setup' | 'playing' | 'roundOver' | 'finished'

export type KarisikSettings = { words: number }

export type KarisikPlayerView = { user: UserDto; total: number; connected: boolean }

/** One guess in the round's feed; `id` counts up within the round. */
export type FeedRow = { id: number; user: string; text: string; correct: boolean; points: number }

export type Solved = { user: string; points: number }

export type KarisikView = {
  stage: KarisikStage
  isHost: boolean
  isPlayer: boolean
  settings: KarisikSettings
  players: KarisikPlayerView[]
  round: number
  /** Everyone sees the same order. */
  scrambled: string | null
  length: number
  /** The first letter, once 20 seconds are left. */
  hint: string | null
  /** Only once the round is over. */
  word: string | null
  remainingMs: number
  /** How long until I may guess again. */
  cooldownMs: number
  feed: FeedRow[]
  solved: Solved | null
  winners: string[]
}

export const WORD_OPTIONS = [10, 15, 20, 30, 40, 50]
export const MIN_PLAYERS = 2
export const ROUND_MS = 45_000
export const HURRY_MS = 10_000
export const MAX_GUESS = 20
