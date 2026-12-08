import { useCallback } from 'react'
import { useRealtime } from '../lib/realtime'
import { useToast } from '../ui/Toast'

/** Sends a game action; a refusal from the server ("3 sn bekle", "Çinko yok.") is shown as a toast. */
export function useGameAction() {
  const { invoke } = useRealtime()
  const toast = useToast()
  return useCallback(
    async (action: string, payload: object = {}) => {
      const result = await invoke<string>('GameAction', action, payload).catch((e: Error) => e.message)
      if (result !== 'ok') toast(result, 'error')
      return result === 'ok'
    },
    [invoke, toast],
  )
}
