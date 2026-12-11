import { useEffect, useState } from 'react'
import { useRealtime } from '../../lib/realtime'
import type { Drawing } from './types'

/** Drawings never change once made, so each is fetched once per page load. */
const loaded = new Map<string, Drawing>()
const pending = new Map<string, Promise<Drawing | null>>()

/** For tests. */
export function clearAssets() {
  loaded.clear()
  pending.clear()
}

/** Puts a drawing we already have (our own, just sent) in the cache. */
export function keepAsset(id: string, drawing: Drawing) {
  loaded.set(id, drawing)
}

/**
 * The drawing with this id, fetched from the game with GameAsset: null while loading, 'missing' if the server would
 * not give it (it asks again after a reconnect).
 */
export function useAsset(id: string | null): Drawing | null | 'missing' {
  const { invoke, status } = useRealtime()
  const [, setVersion] = useState(0)
  const [missing, setMissing] = useState<string | null>(null)

  useEffect(() => {
    if (!id || loaded.has(id) || status !== 'connected') return
    let live = true
    let request = pending.get(id)
    if (!request) {
      request = invoke<Drawing | null>('GameAsset', id).catch(() => null)
      pending.set(id, request)
    }
    void request.then((d) => {
      pending.delete(id)
      if (d) loaded.set(id, d)
      if (!live) return
      if (d) setVersion((v) => v + 1)
      else setMissing(id)
    })
    return () => {
      live = false
    }
  }, [id, invoke, status])

  if (!id) return null
  return loaded.get(id) ?? (missing === id ? 'missing' : null)
}
