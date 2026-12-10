import { COLOR_NAMES, type Card, type CardColor } from './types'

export const COLOR_HEX: Record<CardColor, string> = {
  kiremit: '#b8432f',
  hardal: '#d9a441',
  cuha: '#1f5c45',
  murdum: '#6d3b5e',
}
export const INK = '#2a2118'
export const CREAM = '#fffaf0'

/** The color-blind cue: each color's own corner pattern. */
export const PATTERNS: Record<CardColor, 'cizgi' | 'nokta' | 'dalga' | 'kare'> = {
  kiremit: 'cizgi',
  hardal: 'nokta',
  cuha: 'dalga',
  murdum: 'kare',
}

const KIND_NAMES = { atla: 'Atla', don: 'Dön', arti2: '+2' } as const

/** "Kiremit 5", "Hardal Atla", "Mürdüm +2", "Renk", "+4 Renk". */
export function cardLabel(c: Card) {
  if (c.kind === 'renk') return 'Renk'
  if (c.kind === 'arti4') return '+4 Renk'
  const color = c.color ? COLOR_NAMES[c.color] : ''
  return `${color} ${c.kind === 'sayi' ? c.number : KIND_NAMES[c.kind]}`
}

export const isWild = (c: Card) => c.kind === 'renk' || c.kind === 'arti4'
