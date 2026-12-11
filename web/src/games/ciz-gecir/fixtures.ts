import { user } from '../../test/fakes'
import type { CizView, EntryView, MyTask } from './types'

export const me = user('ali', 4821)
export const host = user('veli', 1234)
export const ayse = user('ayse', 2222)

export const text = (author: string, t: string, over: Partial<EntryView> = {}): EntryView => ({
  author, kind: 'text', text: t, drawingId: null, empty: false, suggested: false, ...over,
})
export const drawing = (author: string, id: string, over: Partial<EntryView> = {}): EntryView => ({
  author, kind: 'drawing', text: null, drawingId: id, empty: false, suggested: false, ...over,
})

export function task(over: Partial<MyTask> = {}): MyTask {
  return { kind: 'write', prompt: null, redo: false, promptSkipped: false, submitted: false, text: null, drawingId: null, idea: null, ...over }
}

export function setupView(over: Partial<CizView> = {}): CizView {
  return {
    gameId: 'abcd1234',
    stage: 'setup',
    isHost: false,
    isPlayer: false,
    settings: { pace: 'normal', length: 'tam' },
    players: [],
    candidates: [host, me, ayse],
    step: 0,
    steps: 0,
    kind: null,
    remainingMs: null,
    task: null,
    done: [],
    show: null,
    albums: null,
    ...over,
  }
}

export function playingView(over: Partial<CizView> = {}): CizView {
  return setupView({
    stage: 'playing',
    isPlayer: true,
    players: [host, me, ayse],
    candidates: [],
    steps: 3,
    kind: 'write',
    remainingMs: 40_000,
    task: task(),
    ...over,
  })
}

export function albumView(over: Partial<CizView> = {}): CizView {
  return setupView({
    stage: 'album',
    isPlayer: true,
    players: [ayse, host, me],
    candidates: [],
    steps: 3,
    show: { album: 0, albums: 3, owner: ayse.id, revealed: 1, total: 3, entries: [text(ayse.id, 'Penguen sörf yapıyor.')] },
    ...over,
  })
}

export function finishedView(over: Partial<CizView> = {}): CizView {
  return setupView({
    stage: 'finished',
    isPlayer: true,
    players: [ayse, host, me],
    candidates: [],
    steps: 3,
    albums: [
      { owner: ayse.id, entries: [text(ayse.id, 'Penguen sörf yapıyor.'), drawing(host.id, 'd1'), text(me.id, 'Kuş yüzüyor')] },
      { owner: host.id, entries: [text(host.id, 'Kedi uzayda.'), drawing(me.id, 'd2'), text(ayse.id, 'Ay kedisi')] },
      { owner: me.id, entries: [text(me.id, 'Fil bale yapıyor.', { suggested: true }), drawing(ayse.id, 'd3', { empty: true, drawingId: null }), text(host.id, 'Fil dans')] },
    ],
    ...over,
  })
}
