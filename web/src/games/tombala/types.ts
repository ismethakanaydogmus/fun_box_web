import type { UserDto } from '../../lib/types'

export type Stage = 1 | 2 | 3
export interface TicketDto {
  rows: number[][]
}
export interface MarkedTicket extends TicketDto {
  marked: number[]
}
export interface Winner {
  stage: Stage
  user: UserDto
  cardIndex: number
  card: MarkedTicket
}
export interface TombalaDrawState {
  drawn: number[]
  participant: boolean
  myCards: MarkedTicket[]
  claimable: Stage[]
  winners: Winner[]
  drawCooldownMs: number
  drawBlockedMs: number
  tombalaWon: boolean
}
export interface TombalaView {
  stage: 'setup' | 'drawing'
  isHost: boolean
  myCards: TicketDto[]
  counts: { user: UserDto; cards: number }[]
  maxCards: number
  drawing: TombalaDrawState | null
}

export const STAGE_NAMES: Record<Stage, string> = { 1: '1. Çinko', 2: '2. Çinko', 3: 'Tombala' }

/** Text of the claim button: one press claims every stage the player has earned. */
export function claimLabel(stages: Stage[]) {
  if (stages.includes(3)) return 'Tombala!'
  return stages.length > 1 ? '1. ve 2. Çinko!' : `${STAGE_NAMES[stages[0]]}!`
}
