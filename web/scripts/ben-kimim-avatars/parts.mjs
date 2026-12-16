// Drawing parts for the Ben Kimim portraits: one 120×140 head-and-shoulders card per person, in the site's look
// (ink outlines, flat fills). Every trait a player can ask about is drawn big enough to read at 75 px.

export const INK = '#2a2118'
export const PAPER = '#f4ecdc'
export const CARD = '#fffaf0'

export const SKIN = ['#f7dcc4', '#eebf98', '#d49a6a', '#a8693f', '#6b3f24']
/** Hair colours differ in lightness as well as hue, so they still read apart with colour blindness. */
export const HAIR = { siyah: '#2b2622', kahve: '#6b3f22', sari: '#ecbf3a', kizil: '#e0622a', beyaz: '#d9d6cf' }
/** Shirt colours, also apart in lightness: green darkest, then red, blue, mustard lightest. */
export const CLOTH = { kirmizi: '#b8432f', yesil: '#1f5c45', mavi: '#4f8fc0', hardal: '#e0b04a' }
/** Hats stay neutral and never take a hair colour, so the hair under them still reads. */
const HAT_COLOR = { bere: '#5f6b2d', kasket: '#46505e', fotr: '#9a8f80' }
const SCARF = '#6d3b5e'

const line = (d, w = 3, color = INK) =>
  `<path d="${d}" fill="none" stroke="${color}" stroke-width="${w}" stroke-linecap="round" stroke-linejoin="round"/>`
const shape = (d, fill, w = 3) => `<path d="${d}" fill="${fill}" stroke="${INK}" stroke-width="${w}" stroke-linejoin="round"/>`
/** Thin hair strands: what tells hair from a cap or a scarf at a glance. */
const strands = (d) => line(d, 1.6, 'rgba(42,33,24,.42)')
const circle = (cx, cy, r, fill, w = 3) => `<circle cx="${cx}" cy="${cy}" r="${r}" fill="${fill}" stroke="${INK}" stroke-width="${w}"/>`

// ---------- body ----------

const SHIRT = 'M10 142 C10 115 29 101 60 101 C91 101 110 115 110 142 Z'

function body(shirt, skin, striped) {
  return [
    shape('M50 82 L50 104 L70 104 L70 82 Z', skin),
    shape(SHIRT, shirt),
    striped ? stripes() : '',
    shape('M47 101 L60 117 L73 101 Z', skin, 2.6),
  ].join('')
}

/** Three light bands across the shirt, kept inside it. */
function stripes() {
  const band = (y) => `<rect x="0" y="${y}" width="120" height="5.2" fill="${CARD}" stroke="rgba(42,33,24,.4)" stroke-width="1.2"/>`
  return `<clipPath id="bk-shirt"><path d="${SHIRT}"/></clipPath><g clip-path="url(#bk-shirt)">${band(108)}${band(117.5)}${band(127)}</g>` + shape(SHIRT, 'none')
}

/** A long cream tie down the middle of the chest. */
function tie() {
  return shape('M55.5 103 L64.5 103 L62.6 110.5 L57.4 110.5 Z', CARD, 2.4) + shape('M57.4 110.5 L62.6 110.5 L66 127 L60 133 L54 127 Z', CARD, 2.4)
}

/** A plum scarf wound round the neck, its fringed end falling on the left of the chest, clear of a tie. */
function scarf() {
  return (
    shape('M37.5 103 L52 106 L50.5 127.5 L36 125 Z', SCARF, 2.6) +
    line('M37.5 125.3 L36.8 130 M41.5 126 L41 130.7 M45.5 126.7 L45.2 131.4 M49.3 127.3 L49.1 132', 2.4) +
    line('M37.2 110 L51.6 112.6 M36.8 117.5 L51.2 120', 2.2, 'rgba(255,250,240,.5)') +
    shape('M38.5 93.5 C50 102 70 102 81.5 93.5 L83 106.5 C70 115 50 115 37 106.5 Z', SCARF) +
    line('M47 103.5 L46 110.5 M60 105.2 L60 112.2 M73 103.5 L74 110.5', 1.6, 'rgba(255,250,240,.5)')
  )
}

// ---------- head ----------

const HEADS = [
  'M35 62 C35 42 46 33 60 33 C74 33 85 42 85 62 C85 80 75 92 60 92 C45 92 35 80 35 62 Z', // oval
  'M33 62 C33 44 45 34 60 34 C75 34 87 44 87 62 C87 80 76 91 60 91 C44 91 33 80 33 62 Z', // round
  'M35 50 C35 38 46 33 60 33 C74 33 85 38 85 50 L85 74 C85 86 74 92 60 92 C46 92 35 86 35 74 Z', // square
]

function head(shapeIx, skin) {
  return circle(35, 65, 6.5, skin, 2.6) + circle(85, 65, 6.5, skin, 2.6) + shape(HEADS[shapeIx], skin)
}

function face(a) {
  const woman = a.gender === 'k'
  const brow = woman ? 2.2 : 3.2
  const parts = [
    line(woman ? 'M44.5 54 Q50 49.5 55.5 53' : 'M43.5 55 Q50 50.5 56.5 54', brow),
    line(woman ? 'M64.5 53 Q70 49.5 75.5 54' : 'M63.5 54 Q70 50.5 76.5 55', brow),
    `<circle cx="50" cy="63" r="3.3" fill="${INK}"/><circle cx="70" cy="63" r="3.3" fill="${INK}"/>`,
    `<circle cx="51.1" cy="61.9" r="1" fill="#fff"/><circle cx="71.1" cy="61.9" r="1" fill="#fff"/>`,
    line('M60.5 64 Q57.5 71 61 72', 2.2),
    `<circle cx="44.5" cy="73" r="4.5" fill="#e07a5f" opacity=".32"/><circle cx="75.5" cy="73" r="4.5" fill="#e07a5f" opacity=".32"/>`,
  ]
  if (woman) parts.push(line('M46.8 61.2 L43.6 58.8', 2), line('M73.2 61.2 L76.4 58.8', 2))
  return parts.join('')
}

function mouth(a) {
  return a.gender === 'k' ? line('M53 79.5 Q60 85.5 67 79.5', 3.2, '#b8432f') : line('M53 79.5 Q60 85 67 79.5', 2.8)
}

// ---------- hair ----------

function hairBack(a, color) {
  switch (a.hair) {
    case 'uzun':
      return shape('M27 112 C20 64 29 23 60 23 C91 23 100 64 93 112 Z', color) + strands('M30 62 C28 76 29 90 29 104 M90 62 C92 76 91 90 91 104 M34 44 C31 52 30 58 31 66 M86 44 C89 52 90 58 89 66')
    case 'kisa':
      return a.gender === 'k' ? shape('M30 84 C26 48 36 24 60 24 C84 24 94 48 90 84 C84 88 80 86 79 80 L41 80 C40 86 36 88 30 84 Z', color) : ''
    case 'topuz':
      return circle(60, 19, 12.5, color) + shape('M33 68 C30 40 42 26 60 26 C78 26 90 40 87 68 Z', color)
    case 'kivircik': {
      let out = ''
      for (let deg = -205; deg <= 25; deg += 23) {
        const r = (deg * Math.PI) / 180
        const cx = (60 + Math.cos(r) * 29).toFixed(1)
        const cy = (63 + Math.sin(r) * 33).toFixed(1)
        out += circle(cx, cy, 10.5, color, 2.6)
      }
      return out
    }
    default:
      return ''
  }
}

/** Long hair falls over the shoulders in front of the shirt, which is what tells it apart from a bob. */
function hairLocks(a, color) {
  if (a.hair !== 'uzun') return ''
  return (
    shape('M36 57 C28 73 33 86 28 98 C25 106 28 114 24 121 C30 124.5 37 123.5 41.5 119 C41 109 38 100 41 90 C43.5 80 41 72 42.5 65 Z', color) +
    shape('M84 57 C92 73 87 86 92 98 C95 106 92 114 96 121 C90 124.5 83 123.5 78.5 119 C79 109 82 100 79 90 C76.5 80 79 72 77.5 65 Z', color) +
    strands('M35 74 C33 86 34 98 31 112 M84.5 74 C87 86 86 98 89 112')
  )
}

function hairFront(a, color) {
  switch (a.hair) {
    case 'kisa':
      return a.gender === 'k'
        ? shape('M35 58 C34 36 49 28 62 29 C77 30 88 40 85.5 59 L82 51 L78.5 55 L75 47.5 L69.5 51.5 L64 45 L58 49.5 L52 45.5 L47 51 L42.5 49 L39 56 Z', color) +
            strands('M45 37 Q52 33 60 33 M64 34 Q73 36 79 43 M41 46 Q46 41 52 39')
        : shape('M35 59 C32 35 47 26 61 26 C77 26 89 35 85.5 59 L82.5 50 L78.5 55 L75 46.5 L69 51.5 L64 44.5 L58.5 50.5 L53 44.5 L47.5 51 L42.5 47 L38.5 56 Z', color) +
            strands('M47 33 Q55 29 63 30 M66 32 Q74 34 80 40 M42 42 Q47 37 53 35')
    case 'uzun':
      return (
        shape('M35 61 C33 37 46 28 60 28 C74 28 87 37 85 61 C81 50 73 43 64.5 41.5 L60 33.5 L55.5 41.5 C47 43 39 50 35 61 Z', color) +
        strands('M57 34 C49 36 42 42 39 51 M63 34 C71 36 78 42 81 51')
      )
    case 'topuz':
      return (
        shape('M35 56 C36 39 48 31 60 31 C72 31 84 39 85 56 C80 45 71 39 60 39 C49 39 40 45 35 56 Z', color) +
        strands('M44 41 Q52 35 60 35 Q68 35 76 41') +
        strands('M52 17 Q60 11 68 17 M51 22.5 Q60 16.5 69 22.5') +
        line('M50 28 Q60 32 70 28', 2.4)
      )
    case 'kivircik':
      return [[46, 38], [56, 34], [66, 34], [75, 39]].map(([x, y]) => circle(x, y, 7, color, 2.4)).join('')
    default:
      return ''
  }
}

/** Under a hat the hair still shows as a fringe and at the temples, so its colour can be asked about. */
function hatFringe(color) {
  return shape('M37 47 L83 47 L81.5 54.5 L76.5 50.5 L71 55.5 L65.5 50.5 L60 55.5 L54.5 50.5 L49 55.5 L43.5 50.5 L38.5 54.5 Z', color, 2.4)
}

function templeHair(color) {
  return shape('M34.5 49 C33.5 59 35 68 37.5 74 L42.5 72 C40.5 65 40.5 57 41.5 49 Z', color, 2.4) + shape('M85.5 49 C86.5 59 85 68 82.5 74 L77.5 72 C79.5 65 79.5 57 78.5 49 Z', color, 2.4)
}

// ---------- extras ----------

function beard(color) {
  return shape('M35 66 C35 93 47 107 60 107 C73 107 85 93 85 66 C82 79 75 85 67 86.5 Q60 83.5 53 86.5 C45 85 38 79 35 66 Z', color)
}

function mustache(color) {
  return shape('M45.5 78.5 C49 71.5 56 71 60 75 C64 71 71 71.5 74.5 78.5 C69 77 64.5 77.5 60 79 C55.5 77.5 51 77 45.5 78.5 Z', color, 2.2)
}

function glasses(round) {
  const lens = round
    ? circle(50, 63, 8.6, 'rgba(255,255,255,.22)', 3) + circle(70, 63, 8.6, 'rgba(255,255,255,.22)', 3)
    : `<rect x="40.5" y="56" width="19" height="14" rx="3.5" fill="rgba(255,255,255,.22)" stroke="${INK}" stroke-width="3"/>` +
      `<rect x="60.5" y="56" width="19" height="14" rx="3.5" fill="rgba(255,255,255,.22)" stroke="${INK}" stroke-width="3"/>`
  return lens + line('M58.6 62 Q60 60.4 61.4 62', 2.6) + line('M41.4 61 L35.5 59.5', 2.6) + line('M78.6 61 L84.5 59.5', 2.6)
}

function hat(style, color) {
  switch (style) {
    case 'bere':
      return (
        circle(60, 19.5, 7, color) +
        shape('M32 49 C30 21 90 21 88 49 Z', color) +
        shape('M30 43.5 Q60 39 90 43.5 L90 51.5 Q60 47 30 51.5 Z', color) +
        line('M38 44.6 L38 49.8 M46 43.2 L46 48.4 M54 42.4 L54 47.6 M62 42.3 L62 47.5 M70 42.7 L70 47.9 M78 43.5 L78 48.7', 1.6, 'rgba(42,33,24,.45)')
      )
    case 'kasket':
      return shape('M33 49 C31 28 49 22 62 23 C78 24 89 32 87 49 Z', color) + shape('M33 47 Q62 41 99 49.5 Q95 56 62 53.5 Q44 52.5 33 47 Z', color) + `<circle cx="60" cy="24.5" r="2.4" fill="${INK}"/>`
    default: // fotr
      return `<ellipse cx="60" cy="43" rx="41" ry="7.5" fill="${color}" stroke="${INK}" stroke-width="3"/>` + shape('M38 43 L41.5 20 Q60 14 78.5 20 L82 43 Z', color) + shape('M39.2 35 L80.8 35 L81.7 41 L38.3 41 Z', INK, 2)
  }
}

function earrings() {
  const hoop = (cx) => `<circle cx="${cx}" cy="76.5" r="5.8" fill="none" stroke="${INK}" stroke-width="5.2"/><circle cx="${cx}" cy="76.5" r="5.8" fill="none" stroke="#e8b43c" stroke-width="2.6"/>`
  return hoop(34) + hoop(86)
}

// ---------- the whole portrait ----------

/**
 * @param {import('./catalog.mjs').Person} a one catalog entry
 * @param {{ face: number, hat: string, glasses: boolean }} look variety that is not a question (face shape, hat and frame style)
 */
export function portrait(a, look) {
  const skin = SKIN[a.skin]
  const hair = HAIR[a.hairColor]
  const parts = [
    `<rect width="120" height="140" fill="${PAPER}"/>`,
    hairBack(a, hair),
    body(CLOTH[a.shirt], skin, a.stripes),
    a.tie ? tie() : '',
    a.scarf ? scarf() : '',
    hairLocks(a, hair),
    head(look.face, skin),
    a.hat ? hatFringe(hair) : '',
    face(a),
    a.facialHair === 'sakal' ? beard(hair) : '',
    mouth(a),
    a.facialHair === 'biyik' ? mustache(hair) : '',
    a.hat ? '' : hairFront(a, hair),
    a.hat ? templeHair(hair) : '',
    a.glasses ? glasses(look.glasses) : '',
    a.hat ? hat(look.hat, HAT_COLOR[look.hat]) : '',
    a.earrings ? earrings() : '',
  ]
  return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="6 4 108 126">${parts.join('')}</svg>\n`
}
