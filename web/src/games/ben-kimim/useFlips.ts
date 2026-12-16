import { useState } from 'react'
import { useGameAction } from '../useGameAction'
import type { BkView } from './types'

type Pending = { hand: number; map: Map<string, boolean> }

/**
 * My lowered people: the server's list with my taps on top, so a tap shows at once.
 * A tap the server refuses is taken back; a new hand starts clean.
 */
export function useFlips(view: BkView) {
  const act = useGameAction()
  const [pending, setPending] = useState<Pending>({ hand: view.hand, map: new Map() })
  const map = pending.hand === view.hand ? pending.map : new Map<string, boolean>()

  const server = new Set(view.down)
  const down = new Set(server)
  for (const [id, isDown] of map) {
    if (isDown) down.add(id)
    else down.delete(id)
  }

  function toggle(id: string) {
    const next = !down.has(id)
    const hand = view.hand
    setPending((p) => {
      const m = new Map(p.hand === hand ? p.map : [])
      // Taps the server already agrees with are done; only the open ones stay.
      for (const [k, v] of m) if (server.has(k) === v) m.delete(k)
      m.set(id, next)
      return { hand, map: m }
    })
    void act('flip', { hand, avatar: id, down: next }).then((ok) => {
      if (ok) return
      setPending((p) => {
        if (p.hand !== hand || p.map.get(id) !== next) return p
        const m = new Map(p.map)
        m.delete(id)
        return { hand, map: m }
      })
    })
  }

  return { down, toggle }
}
