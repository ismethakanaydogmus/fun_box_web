import type { UserDto } from '../../lib/types'

export type Pace = 'hizli' | 'normal' | 'yavas' | 'suresiz'
export type Length = 'tam' | 'kisa'
export interface CizSettings {
  pace: Pace
  length: Length
}

export type StepKind = 'write' | 'draw' | 'describe'

export interface EntryView {
  author: string
  kind: 'text' | 'drawing'
  text: string | null
  drawingId: string | null
  empty: boolean
  suggested: boolean
}

export interface MyTask {
  kind: StepKind
  prompt: EntryView | null
  redo: boolean
  promptSkipped: boolean
  submitted: boolean
  text: string | null
  drawingId: string | null
  idea: string | null
}

export interface ShowView {
  album: number
  albums: number
  owner: string
  revealed: number
  total: number
  entries: EntryView[]
}

export interface AlbumView {
  owner: string
  entries: EntryView[]
}

export interface CizView {
  gameId: string
  stage: 'setup' | 'playing' | 'album' | 'finished'
  isHost: boolean
  isPlayer: boolean
  settings: CizSettings
  players: UserDto[]
  candidates: UserDto[]
  step: number
  steps: number
  kind: StepKind | null
  remainingMs: number | null
  task: MyTask | null
  done: string[]
  show: ShowView | null
  albums: AlbumView[] | null
}

/** A stroke (colour and width are palette indexes; p is x,y,x,y… on the 800×800 canvas), a fill, or a clear. */
export type Op = { t: 's'; c: number; w: number; p: number[] } | { t: 'f'; c: number; x: number; y: number } | { t: 'c' }

export interface Drawing {
  ops: Op[]
}
