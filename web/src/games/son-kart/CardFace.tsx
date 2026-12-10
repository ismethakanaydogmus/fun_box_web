import { useId, type ReactNode } from 'react'
import { cardLabel, COLOR_HEX, CREAM, INK, PATTERNS } from './cards'
import type { Card } from './types'

const WIDTHS = { sm: 38, md: 60, lg: 86 }

/** One card, drawn in SVG: an inked rounded card with a big mark in the middle and small copies in two corners. */
export function CardFace({
  card,
  size = 'md',
  faceDown = false,
  dim = false,
}: {
  card: Card
  size?: 'sm' | 'md' | 'lg'
  faceDown?: boolean
  dim?: boolean
}) {
  const w = WIDTHS[size]
  const body = faceDown || !card.color ? INK : COLOR_HEX[card.color]
  return (
    <svg
      role="img"
      aria-label={faceDown ? 'Kapalı kart' : cardLabel(card)}
      viewBox="0 0 60 90"
      width={w}
      height={w * 1.5}
      className={`block shrink-0 ${dim ? 'opacity-45' : ''}`}
      style={size === 'sm' ? undefined : { filter: `drop-shadow(2px 2px 0 ${INK})` }}
    >
      <rect x="1.5" y="1.5" width="57" height="87" rx="8" fill={body} stroke={INK} strokeWidth="3" />
      {faceDown ? (
        <Back />
      ) : (
        <>
          <rect x="6" y="6" width="48" height="78" rx="5" fill="none" stroke={CREAM} strokeOpacity=".5" strokeWidth="1.2" />
          <g transform="translate(30 45)">
            <Mark card={card} />
          </g>
          <g transform="translate(12 16)">
            <Corner card={card} />
          </g>
          <g transform="translate(48 74) rotate(180)">
            <Corner card={card} />
          </g>
          {card.color && (
            <>
              <g transform="translate(41 9)">
                <Pattern kind={PATTERNS[card.color]} />
              </g>
              <g transform="translate(19 81) rotate(180)">
                <Pattern kind={PATTERNS[card.color]} />
              </g>
            </>
          )}
        </>
      )}
    </svg>
  )
}

function Back() {
  const id = useId()
  return (
    <>
      <defs>
        <pattern id={id} width="8" height="8" patternUnits="userSpaceOnUse" patternTransform="rotate(45)">
          <path d="M0 4h8" stroke={COLOR_HEX.hardal} strokeOpacity=".35" strokeWidth="1.4" />
        </pattern>
      </defs>
      <rect x="6" y="6" width="48" height="78" rx="5" fill={`url(#${id})`} stroke={COLOR_HEX.hardal} strokeWidth="1.6" />
      <g transform="translate(30 45) scale(.75)">
        <Pinwheel />
      </g>
    </>
  )
}

function Num({ n, size }: { n: string; size: number }) {
  return (
    <text
      textAnchor="middle"
      dominantBaseline="central"
      fontSize={size}
      fontWeight="800"
      className="font-display"
      fill={CREAM}
      stroke={INK}
      strokeWidth={size / 14}
      paintOrder="stroke"
    >
      {n}
    </text>
  )
}

function Mark({ card }: { card: Card }): ReactNode {
  switch (card.kind) {
    case 'sayi':
      return (
        <>
          <Num n={String(card.number)} size={44} />
          {/* 6 and 9 look alike upside down. */}
          {(card.number === 6 || card.number === 9) && <rect x="-9" y="19" width="18" height="3" rx="1.5" fill={CREAM} stroke={INK} strokeWidth="1" />}
        </>
      )
    case 'atla':
      return <Skip />
    case 'don':
      return <Turn />
    case 'arti2':
    case 'arti4':
      return (
        <>
          {card.kind === 'arti4' ? (
            <g transform="translate(0 -12) scale(.6)">
              <Pinwheel />
            </g>
          ) : (
            <g transform="translate(0 -4)">
              <Stack />
            </g>
          )}
          {/* Clear of the lower corner's copy. */}
          <g transform="translate(0 14)">
            <Num n={card.kind === 'arti2' ? '+2' : '+4'} size={17} />
          </g>
        </>
      )
    case 'renk':
      return <Pinwheel />
  }
}

function Corner({ card }: { card: Card }): ReactNode {
  switch (card.kind) {
    case 'sayi':
      return <Num n={String(card.number)} size={14} />
    case 'arti2':
      return <Num n="+2" size={11} />
    case 'arti4':
      return <Num n="+4" size={11} />
    case 'atla':
      return (
        <g transform="scale(.36)">
          <Skip />
        </g>
      )
    case 'don':
      return (
        <g transform="scale(.36)">
          <Turn />
        </g>
      )
    case 'renk':
      return (
        <g transform="scale(.36)">
          <Pinwheel />
        </g>
      )
  }
}

/** Atla: a crossed-out circle. */
function Skip() {
  return (
    <g fill="none" stroke={CREAM} strokeWidth="5" strokeLinecap="round">
      <circle r="14" />
      <path d="M-10 10 10 -10" />
    </g>
  )
}

/** Dön: two curved arrows chasing each other. */
function Turn() {
  const arrow = (
    <>
      <path d="M-13 -1A13 13 0 0 1 7 -11" fill="none" stroke={CREAM} strokeWidth="4.5" strokeLinecap="round" />
      <path d="M3 -17 13 -9 3 -4Z" fill={CREAM} />
    </>
  )
  return (
    <g>
      {arrow}
      <g transform="rotate(180)">{arrow}</g>
    </g>
  )
}

/** +2: two card outlines, one over the other. */
function Stack() {
  return (
    <g transform="translate(0 -8)" stroke={INK} strokeWidth="2" fill={CREAM}>
      <rect x="-13" y="-14" width="15" height="21" rx="3" transform="rotate(-10)" />
      <rect x="-2" y="-11" width="15" height="21" rx="3" transform="rotate(8)" />
    </g>
  )
}

/** The wild mark: a four-color pinwheel. */
function Pinwheel() {
  const colors = [COLOR_HEX.kiremit, COLOR_HEX.hardal, COLOR_HEX.cuha, COLOR_HEX.murdum]
  return (
    <g stroke={INK} strokeWidth="2" strokeLinejoin="round">
      {colors.map((c, i) => (
        <path key={c} d="M0 0V-18Q14 -16 12 -2Z" fill={c} transform={`rotate(${i * 90})`} />
      ))}
    </g>
  )
}

/** A 12×12 corner motif: lines, dots, waves or squares, so colors differ by more than hue. */
function Pattern({ kind }: { kind: 'cizgi' | 'nokta' | 'dalga' | 'kare' }) {
  const s = { stroke: CREAM, strokeWidth: 1.6, fill: 'none', strokeLinecap: 'round' as const }
  return (
    <g data-pattern={kind} opacity=".85">
      {kind === 'cizgi' && <path d="M0 12 12 0M0 6 6 0M6 12 12 6" {...s} />}
      {kind === 'nokta' &&
        [
          [2.5, 2.5],
          [9.5, 2.5],
          [2.5, 9.5],
          [9.5, 9.5],
        ].map(([x, y]) => <circle key={`${x}${y}`} cx={x} cy={y} r="1.7" fill={CREAM} />)}
      {kind === 'dalga' && <path d="M0 4q3-3 6 0t6 0M0 9.5q3-3 6 0t6 0" {...s} />}
      {kind === 'kare' && (
        <g fill={CREAM}>
          <rect x="0.5" y="0.5" width="4.5" height="4.5" />
          <rect x="7" y="7" width="4.5" height="4.5" />
        </g>
      )}
    </g>
  )
}
