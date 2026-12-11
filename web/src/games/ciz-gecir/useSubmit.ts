import { useCallback, useEffect, useRef } from 'react'
import { useGameAction } from '../useGameAction'
import type { CizView, Drawing } from './types'

export type Work = { text: string } | { drawing: Drawing }

/** Sends the step's work; a second press while the first is on its way does nothing. */
export function useSubmit(view: CizView) {
  const act = useGameAction()
  const busy = useRef(false)
  return useCallback(
    async (work: Work) => {
      if (busy.current) return false
      busy.current = true
      try {
        return await act('submit', { step: view.step, ...work })
      } finally {
        busy.current = false
      }
    },
    [act, view.step],
  )
}

/**
 * When the step's time runs out (or the host ends it), sends what is on screen once, so nothing is lost: the server
 * still takes it for a few seconds. Nothing is sent if there is nothing to send.
 */
export function useAutoSubmit(view: CizView, left: number, work: () => Work | null, submit: (w: Work) => Promise<boolean>) {
  const fired = useRef<number | null>(null)
  const latest = useRef(work)
  useEffect(() => {
    latest.current = work
  })
  useEffect(() => {
    if (view.remainingMs === null || left > 0 || view.task?.submitted || fired.current === view.step) return
    fired.current = view.step
    const w = latest.current()
    if (w) void submit(w)
  }, [left, view.remainingMs, view.step, view.task?.submitted, submit])
}
