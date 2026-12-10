import { useLayoutEffect, useRef, type RefObject } from 'react'
import type { Move } from './types'

const EASE = 'cubic-bezier(0.2, 0.8, 0.2, 1)'

const center = (el: Element) => {
  const r = el.getBoundingClientRect()
  return { x: r.left + r.width / 2, y: r.top + r.height / 2 }
}

/**
 * Makes the table's moves visible: a played card flies from its player (or my hand) onto the pile, drawn cards fly
 * face down from the draw pile to whoever took them. Inside `root` the spots are marked `data-fly="top"`,
 * `data-fly="pile"`, `data-fly="hand"` and seats by `data-user`. With reduced motion cards just appear.
 */
export function useFlights(move: Move | null, root: RefObject<HTMLElement | null>, meId?: string) {
  const seen = useRef(move?.seq ?? 0)
  useLayoutEffect(() => {
    if (!move || move.seq === seen.current) return
    seen.current = move.seq
    const box = root.current
    if (!box || window.matchMedia?.('(prefers-reduced-motion: reduce)').matches) return
    const find = (sel: string) => box.querySelector<HTMLElement>(sel)
    const spot = (user: string) => (user === meId ? find('[data-fly="hand"]') : find(`[data-user="${user}"]`))

    if (move.kind === 'play') {
      const top = find('[data-fly="top"]')
      const from = spot(move.user)
      if (!top?.animate || !from) return
      const a = center(from)
      const b = center(top)
      top.animate(
        [
          { transform: `translate(${a.x - b.x}px, ${a.y - b.y}px) scale(0.6)`, opacity: 0.7 },
          { transform: 'none', opacity: 1 },
        ],
        { duration: 360, easing: EASE },
      )
      return
    }

    if (move.kind !== 'draw' && move.kind !== 'penalty' && move.kind !== 'catch') return
    const pile = find('[data-fly="pile"]')
    const to = spot(move.user)
    if (!pile || !to) return
    const a = pile.getBoundingClientRect()
    const b = center(to)
    const ghosts: HTMLElement[] = []
    for (let i = 0; i < Math.min(Math.max(move.count, 1), 4); i++) {
      const ghost = pile.cloneNode(true) as HTMLElement
      ghost.setAttribute('aria-hidden', 'true')
      Object.assign(ghost.style, {
        position: 'fixed',
        left: `${a.left}px`,
        top: `${a.top}px`,
        width: `${a.width}px`,
        margin: '0',
        pointerEvents: 'none',
        zIndex: '30',
      })
      document.body.appendChild(ghost)
      ghosts.push(ghost)
      if (!ghost.animate) continue
      const dx = b.x - (a.left + a.width / 2)
      const dy = b.y - (a.top + a.height / 2)
      ghost
        .animate(
          [
            { transform: 'none', opacity: 1 },
            { transform: `translate(${dx}px, ${dy}px) scale(0.5)`, opacity: 0.2 },
          ],
          { duration: 380, delay: i * 90, easing: EASE, fill: 'both' },
        )
        .finished.then(
          () => ghost.remove(),
          () => ghost.remove(),
        )
    }
    for (const g of ghosts) if (!g.animate) g.remove()
  }, [move, root, meId])
}
