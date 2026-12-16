/**
 * The guesser's sounds, made on the spot with Web Audio: no files to load.
 * Browsers only let sound start from a tap, so `prime` is called on the taps that lead to a guess.
 * Without Web Audio every call quietly does nothing.
 */
let ctx: AudioContext | null = null

function audio(): AudioContext | null {
  const Ctor = globalThis.AudioContext ?? (globalThis as { webkitAudioContext?: typeof AudioContext }).webkitAudioContext
  if (!Ctor) return null
  try {
    ctx ??= new Ctor()
    if (ctx.state === 'suspended') void ctx.resume().catch(() => {})
    return ctx
  } catch {
    return null
  }
}

type Tone = { type: OscillatorType; freq: number; to?: number; at: number; dur: number; gain: number }

function tone(c: AudioContext, { type, freq, to, at, dur, gain }: Tone) {
  const osc = c.createOscillator()
  const amp = c.createGain()
  osc.type = type
  osc.frequency.setValueAtTime(freq, at)
  if (to) osc.frequency.exponentialRampToValueAtTime(to, at + dur)
  amp.gain.setValueAtTime(0.0001, at)
  amp.gain.exponentialRampToValueAtTime(gain, at + Math.min(0.03, dur / 3))
  amp.gain.exponentialRampToValueAtTime(0.0001, at + dur)
  osc.connect(amp).connect(c.destination)
  osc.start(at)
  osc.stop(at + dur + 0.05)
}

export function prime() {
  audio()
}

/** A low drone that climbs, over a ticking that speeds up. */
export function tension(ms: number) {
  const c = audio()
  if (!c) return
  const t0 = c.currentTime + 0.02
  const total = ms / 1000
  tone(c, { type: 'triangle', freq: 98, to: 196, at: t0, dur: total, gain: 0.07 })
  tone(c, { type: 'sine', freq: 147, to: 294, at: t0, dur: total, gain: 0.04 })
  let t = 0
  let gap = 0.42
  while (t < total - 0.06) {
    tone(c, { type: 'square', freq: 1200 + t * 220, at: t0 + t, dur: 0.035, gain: 0.05 })
    t += gap
    gap = Math.max(0.07, gap * 0.8)
  }
}

/** A short major arpeggio. */
export function win() {
  const c = audio()
  if (!c) return
  const t0 = c.currentTime + 0.02
  ;[523.25, 659.25, 783.99, 1046.5].forEach((freq, i) =>
    tone(c, { type: 'triangle', freq, at: t0 + i * 0.09, dur: i === 3 ? 0.5 : 0.18, gain: 0.12 }),
  )
}

/** A falling slide. */
export function lose() {
  const c = audio()
  if (!c) return
  const t0 = c.currentTime + 0.02
  tone(c, { type: 'sawtooth', freq: 392, to: 98, at: t0, dur: 0.75, gain: 0.06 })
  tone(c, { type: 'triangle', freq: 196, to: 65, at: t0 + 0.05, dur: 0.8, gain: 0.08 })
}
