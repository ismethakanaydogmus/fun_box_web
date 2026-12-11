import type { Pace, StepKind } from './types'

/** Seconds per step, as the server counts them (CizGecirSession.Duration); null when untimed. */
export function stepSeconds(pace: Pace, kind: StepKind): number | null {
  const normal = kind === 'draw' ? 90 : 40
  if (pace === 'suresiz') return null
  return pace === 'hizli' ? normal / 2 : pace === 'yavas' ? normal * 2 : normal
}
