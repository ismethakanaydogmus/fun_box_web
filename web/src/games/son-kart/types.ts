import type { UserDto } from '../../lib/types'

export type SonKartStage = 'setup' | 'playing' | 'handOver' | 'finished'
export type CardColor = 'kiremit' | 'hardal' | 'cuha' | 'murdum'
export type CardKind = 'sayi' | 'atla' | 'don' | 'arti2' | 'renk' | 'arti4'

/** `color` is null only for the two wild kinds; `number` is 1–9 for "sayi", else 0. */
export type Card = { id: number; color: CardColor | null; kind: CardKind; number: number }

/** `target` 0 means a single hand. */
export type SonKartSettings = { target: number; stacking: boolean }

export type SeatView = { user: UserDto; cards: number; total: number; connected: boolean; lastCard: boolean }

export type MoveKind = 'play' | 'draw' | 'penalty' | 'catch' | 'call'
/** The latest thing that happened at the table; `card` only for "play". */
export type Move = { seq: number; user: string; kind: MoveKind; card: Card | null; count: number }

export type RevealedHand = { user: string; cards: Card[]; points: number }
export type HandResult = { winner: string; points: number; hands: RevealedHand[] }

export type SonKartView = {
  stage: SonKartStage
  isHost: boolean
  isPlayer: boolean
  settings: SonKartSettings
  seats: SeatView[]
  /** My cards, sorted. */
  hand: Card[]
  /** Ids of my cards I may play now. */
  playable: number[]
  top: Card | null
  /** Up to two cards under the top, nearest first. */
  under: Card[]
  color: CardColor | null
  direction: 1 | -1
  turnUser: string | null
  handNo: number
  turn: number
  remainingMs: number
  /** Cards the player on turn owes. */
  penalty: number
  /** The card I just drew and may still play. */
  drawn: number | null
  /** Who forgot to call and can be caught. */
  catchable: string | null
  drawPile: number
  lastMove: Move | null
  result: HandResult | null
  winners: string[]
  /** In setup: everyone connected, seated first. */
  candidates: UserDto[]
}

export const COLORS: CardColor[] = ['kiremit', 'hardal', 'cuha', 'murdum']
export const COLOR_NAMES: Record<CardColor, string> = { kiremit: 'Kiremit', hardal: 'Hardal', cuha: 'Çuha', murdum: 'Mürdüm' }
export const TARGET_OPTIONS = [0, 200, 300, 500]
export const MIN_PLAYERS = 2
export const MAX_SEATS = 10
export const TURN_MS = 45_000
export const HURRY_MS = 10_000
