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
    // Only the current step is worth keeping: drawings are large and the tab's storage is small.
    const keep = key(game, step)
    for (let i = sessionStorage.length - 1; i >= 0; i--) {
      const k = sessionStorage.key(i)
      if (k?.startsWith('ciz:') && k !== keep) sessionStorage.removeItem(k)
    }
    sessionStorage.setItem(keep, JSON.stringify(value))
  } catch {
    // Storage full or blocked: the draft only lives on screen then.
  }
}
