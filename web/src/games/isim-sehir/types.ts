import type { UserDto } from '../../lib/types'

export type IsimSehirStage = 'setup' | 'writing' | 'scoring' | 'result' | 'finished'

export interface IsimSehirSettings {
  categories: string[]
  rounds: number
  seconds: number
  hardLetters: string[]
}
export interface PlayerView {
  user: UserDto
  total: number
  roundPoints: number
  connected: boolean
}
export interface AnswerRow {
  user: string
  text: string | null
  valid: boolean
  same: number
  points: number | null
}
export interface CategoryBoard {
  category: string
  rows: AnswerRow[]
}
export interface IsimSehirView {
  stage: IsimSehirStage
  isHost: boolean
  isPlayer: boolean
  settings: IsimSehirSettings
  players: PlayerView[]
  round: number
  letter: string | null
  remainingMs: number
  final: boolean
  mine: Record<string, string>
  filled: Record<string, number>
  board: CategoryBoard[] | null
  finished: string[]
  winners: string[]
}

/** Category keys in the server's fixed order, with their labels. */
export const CATEGORIES: { key: string; label: string }[] = [
  { key: 'isim', label: 'İsim' },
  { key: 'sehir', label: 'Şehir' },
  { key: 'ulke', label: 'Ülke' },
  { key: 'hayvan', label: 'Hayvan' },
  { key: 'bitki', label: 'Bitki' },
  { key: 'esya', label: 'Eşya' },
  { key: 'meslek', label: 'Meslek' },
  { key: 'unlu', label: 'Ünlü' },
  { key: 'yemek', label: 'Yemek' },
  { key: 'marka', label: 'Marka' },
]
export const ROUND_OPTIONS = [5, 10]
export const SECOND_OPTIONS = [60, 90, 120]
export const HARD_LETTERS = ['J', 'V']
export const MIN_CATEGORIES = 3
export const MAX_ANSWER = 30

export const labelOf = (key: string) => CATEGORIES.find((c) => c.key === key)?.label ?? key

/** Same rule as the server: the first letter, upper-cased the Turkish way, must be the round's letter. */
export const startsWithLetter = (text: string, letter: string) =>
  text.trim().length > 0 && text.trim()[0].toLocaleUpperCase('tr-TR') === letter
