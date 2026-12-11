import { useEffect, useRef } from 'react'
import { SIZE, pointCount, reducedMotion } from './drawing'
import { renderOps, replayer } from './render'
import { useAsset } from './useAsset'

/**
 * A finished drawing, fetched by id. With `replay` it draws itself stroke by stroke (at most 3 seconds) the first time
 * it is shown, unless the reader asked for less motion.
 */
export function DrawingView({ id, label, replay = false, className = '' }: { id: string; label: string; replay?: boolean; className?: string }) {
  const drawing = useAsset(id)
  const ref = useRef<HTMLCanvasElement>(null)
  const ready = drawing && drawing !== 'missing' ? drawing : null

  useEffect(() => {
    const ctx = ready && ref.current?.getContext('2d', { willReadFrequently: true })
    if (!ready || !ctx) return
    if (!replay || reducedMotion()) {
      renderOps(ctx, ready.ops)
      return
    }
    const play = replayer(ctx, ready.ops)
    const duration = Math.min(3000, 500 + pointCount(ready.ops) * 4)
    const start = performance.now()
    let frame = requestAnimationFrame(function step(now) {
      const progress = Math.min(1, (now - start) / duration)
      play(progress)
      if (progress < 1) frame = requestAnimationFrame(step)
    })
    return () => cancelAnimationFrame(frame)
  }, [ready, replay])

  const box = `aspect-square w-full rounded-[10px] border-[3px] border-ink bg-white ${className}`
  if (drawing === 'missing')
    return <p className={`${box} grid place-items-center text-center text-sm text-ink-soft`}>Çizim yüklenemedi</p>
  if (!ready) return <div role="img" aria-label="Çizim yükleniyor" className={`${box} animate-pulse bg-card`} />
  return <canvas ref={ref} role="img" aria-label={label} width={SIZE} height={SIZE} className={`${box} block`} />
}
