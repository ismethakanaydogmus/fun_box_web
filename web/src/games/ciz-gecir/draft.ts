/**
 * What a player has typed or drawn in a step, kept in this tab's sessionStorage so a reload or a dropped
 * connection loses nothing. Keyed by game and step, so an old game's draft never shows up in a new one.
 */
const key = (game: string, step: number) => `ciz:${game}:${step}`

export function loadDraft<T>(game: string, step: number): T | null {
  try {
    const raw = sessionStorage.getItem(key(game, step))
    return raw ? (JSON.parse(raw) as T) : null
  } catch {
    return null
  }
}

export function saveDraft(game: string, step: number, value: unknown) {
  try {
    sessionStorage.setItem(key(game, step), JSON.stringify(value))
  } catch {
    // Storage full or blocked: the draft only lives on screen then.
  }
}
