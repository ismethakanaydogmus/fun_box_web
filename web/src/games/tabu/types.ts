import type { UserDto } from '../../lib/types'

export type TabuStage = 'setup' | 'ready' | 'turn' | 'finished'
export type TabuRole = 'narrator' | 'opponent' | 'teammate' | 'spectator'

export interface TabuSettings {
  turnSeconds: number
  passes: number
  goal: 'score' | 'rounds'
  target: number
}
export interface TeamView {
  name: string
  color: string
  players: UserDto[]
  score: number
}
export interface CardView {
  word: string
  forbidden: string[]
}
export interface TurnView {
  narrator: UserDto
  team: number
  role: TabuRole
  card: CardView | null
  seq: number
  remainingMs: number
  paused: boolean
  passesLeft: number
  correct: number
  passed: number
  taboo: number
}
export interface TurnSummary {
  narrator: UserDto
  team: number
  correct: string[]
  passed: string[]
  taboo: string[]
  timedOut: string | null
  points: number
}
export interface ReadyView {
  narrator: UserDto
  team: number
  isMe: boolean
  last: TurnSummary | null
}
export interface FinishedView {
  winners: number[]
  last: TurnSummary | null
}
export interface TabuView {
  stage: TabuStage
  isHost: boolean
  teams: TeamView[]
  unassigned: UserDto[]
  settings: TabuSettings
  round: number
  turn: TurnView | null
  ready: ReadyView | null
  finished: FinishedView | null
}

/** Team colors from the theme; the server only accepts these keys. */
export const TEAM_COLORS: Record<string, { name: string; bg: string; text: string }> = {
  brick: { name: 'Tuğla', bg: 'bg-brick', text: 'text-card' },
  felt: { name: 'Yeşil', bg: 'bg-felt', text: 'text-card' },
  mustard: { name: 'Hardal', bg: 'bg-mustard', text: 'text-ink' },
  plum: { name: 'Mürdüm', bg: 'bg-plum', text: 'text-card' },
  sea: { name: 'Mavi', bg: 'bg-sea', text: 'text-card' },
  olive: { name: 'Zeytin', bg: 'bg-olive', text: 'text-card' },
}

export const TURN_SECONDS = [30, 45, 60, 90, 120]
export const MAX_TEAMS = 4

/** Default target when the host switches the finish rule. */
export const GOAL_DEFAULTS = { score: 30, rounds: 5 } as const

export function colorOf(team: TeamView) {
  return TEAM_COLORS[team.color] ?? TEAM_COLORS.brick
}

/** "30 puana kadar" / "5 tur" */
export function goalLabel(s: TabuSettings) {
  return s.goal === 'score' ? `${s.target} puana kadar` : `${s.target} tur`
}
