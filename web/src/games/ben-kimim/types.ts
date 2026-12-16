import type { UserDto } from '../../lib/types'

export type BkStage = 'setup' | 'playing' | 'handOver' | 'finished'
/** playing, found, out (a wrong guess) or left (left the room this hand). */
export type BkStatus = 'playing' | 'found' | 'out' | 'left'

export type BkSettings = { hands: number; chat: boolean }

/** `avatar` is null for my own head while I am still guessing. `questions` = turns I had this hand. */
export type BkSeat = {
  user: UserDto
  avatar: string | null
  status: BkStatus
  questions: number
  handPoints: number
  total: number
  connected: boolean
}

/** A guess in its moment of suspense: nobody knows the result yet. */
export type BkGuess = { user: string; avatar: string; remainingMs: number }
/** The last guess, once revealed; `seq` grows with every guess. */
export type BkResult = { seq: number; user: string; avatar: string; correct: boolean; points: number }
export type BkChat = { id: number; user: string; text: string }

export type BkView = {
  stage: BkStage
  isHost: boolean
  isPlayer: boolean
  settings: BkSettings
  /** Setup only: everyone connected, seated first. */
  candidates: UserDto[]
  /** Who plays: in setup who would sit, afterwards the game's players. */
  seated: string[]
  hand: number
  board: string[]
  /** This hand's players in turn order. */
  seats: BkSeat[]
  turnUser: string | null
  turn: number
  /** Null outside a turn and during a guess's suspense. */
  remainingMs: number | null
  /** My own lowered people on this hand's board. */
  down: string[]
  guess: BkGuess | null
  lastResult: BkResult | null
  /** Null when the chat is off. */
  chat: BkChat[] | null
}

export const TURN_MS = 150_000
export const HURRY_MS = 20_000
export const SUSPENSE_MS = 3_000
export const RESULT_MS = 1_800
export const HAND_OPTIONS = [3, 5, 7, 9, 11, 13]
export const MAX_CHAT = 120
export const MIN_PLAYERS = 2
export const MAX_SEATS = 8
