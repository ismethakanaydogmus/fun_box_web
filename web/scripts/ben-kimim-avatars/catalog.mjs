// The 64 Ben Kimim people. One row each: name, hair, hair colour, shirt, facial hair, extras.
// Extras: G glasses, H hat, E earrings, A atkı (scarf), C çizgili (striped shirt), K kravat (tie).
// Found by search.mjs (seed 1): exact trait counts, every pair differs in at least four of the eleven asked
// traits. Women and men alternate in the final order (b01 woman, b02 man, ...); skin tone is dealt in turn.

/** @typedef {{ id: string, name: string, gender: 'k'|'e', hair: 'kisa'|'uzun'|'kivircik'|'topuz',
 *   hairColor: 'siyah'|'kahve'|'sari'|'kizil'|'beyaz', glasses: boolean, hat: boolean, earrings: boolean,
 *   facialHair: 'sakal'|'biyik'|null, shirt: 'kirmizi'|'yesil'|'mavi'|'hardal', scarf: boolean, stripes: boolean,
 *   tie: boolean, skin: number }} Person */

const WOMEN = `
Zeynep   uzun      kizil  hardal   -      G
Elif     topuz     kahve  yesil    -      ECK
Ayşe     kivircik  kahve  kirmizi  -      GHEAC
Fatma    kivircik  kizil  mavi     -      GEC
Merve    kisa      kizil  kirmizi  -      EA
Selin    kisa      kahve  kirmizi  -      GH
Emine    kisa      sari   hardal   -      GHEC
Defne    kisa      kizil  yesil    -      HAK
Ece      topuz     sari   kirmizi  -      GC
Hatice   kivircik  siyah  yesil    -      HE
Buse     kivircik  kizil  hardal   -      HC
Gizem    kisa      kizil  mavi     -      HECK
Nermin   kisa      kizil  yesil    -      GEK
Derya    kivircik  sari   mavi     -      EAK
Leyla    kisa      siyah  hardal   -      GCK
Pınar    kivircik  sari   mavi     -      GHA
İrem     topuz     beyaz  hardal   -      ACK
Necla    uzun      sari   mavi     -      HEAC
Melike   uzun      kizil  hardal   -      GHACK
Esra     kisa      siyah  yesil    -      GHAC
Sevgi    topuz     kahve  yesil    -      GAK
Nazlı    topuz     beyaz  hardal   -      E
Hülya    uzun      siyah  kirmizi  -      EC
Damla    uzun      beyaz  kirmizi  -      HA
Songül   kivircik  siyah  mavi     -      HACK
Ebru     uzun      beyaz  hardal   -      GEAC
Aslı     kivircik  beyaz  mavi     -      GK
Filiz    kivircik  sari   yesil    -      GHCK
Yasemin  kivircik  kahve  hardal   -      A
Canan    uzun      sari   kirmizi  -      HEK
Sibel    topuz     siyah  kirmizi  -      K
Gül      kisa      kahve  mavi     -      GHEAK
`

const MEN = `
Mehmet   uzun      sari   kirmizi  sakal  GHEA
Ahmet    topuz     siyah  yesil    -      AC
Mustafa  topuz     kahve  yesil    -      GE
Ali      kisa      kizil  mavi     -      GHC
Can      topuz     siyah  mavi     biyik  G
Hasan    kivircik  beyaz  mavi     -      HEK
Emre     uzun      kahve  hardal   sakal  GACK
Burak    uzun      kahve  kirmizi  biyik  HEC
Osman    uzun      beyaz  kirmizi  -      GHK
Mert     topuz     sari   kirmizi  sakal  EAC
Kerem    kivircik  kahve  yesil    biyik  HACK
Hüseyin  uzun      beyaz  mavi     -      GHEACK
Arda     kisa      sari   kirmizi  sakal  GEK
Tolga    kisa      kahve  mavi     biyik  E
İbrahim  kivircik  beyaz  hardal   sakal  GHCK
Serkan   topuz     kizil  yesil    biyik  GCK
Onur     uzun      kizil  yesil    -      GHA
Rıza     topuz     sari   mavi     -      CK
Barış    kivircik  sari   kirmizi  -      HAC
Cem      kisa      beyaz  hardal   sakal  HA
Nihat    topuz     beyaz  kirmizi  -      GECK
Kaan     kivircik  sari   hardal   biyik  AK
Oğuz     kivircik  siyah  yesil    sakal  GHEK
Kemal    topuz     kizil  mavi     -      GEAK
Selim    kisa      kizil  yesil    -      HEAC
Orhan    kisa      siyah  yesil    biyik  EACK
Tarık    topuz     beyaz  kirmizi  -      GA
Halil    uzun      siyah  hardal   -      HCK
Efe      uzun      kahve  yesil    -      EAK
Volkan   uzun      siyah  hardal   -      HEA
Sinan    topuz     siyah  hardal   sakal  EK
Murat    kisa      kahve  mavi     biyik  GHEAC
`

function rows(table, gender) {
  return table
    .trim()
    .split('\n')
    .map((row) => {
      const [name, hair, hairColor, shirt, facial, extras] = row.trim().split(/\s+/)
      return { name, gender, hair, hairColor, shirt, facialHair: facial === '-' ? null : facial, extras }
    })
}

const women = rows(WOMEN, 'k')
const men = rows(MEN, 'e')

/** @type {Person[]} */
export const PEOPLE = women.flatMap((w, i) => [w, men[i]]).map((p, i) => ({
  id: `b${String(i + 1).padStart(2, '0')}`,
  name: p.name,
  gender: p.gender,
  hair: p.hair,
  hairColor: p.hairColor,
  glasses: p.extras.includes('G'),
  hat: p.extras.includes('H'),
  earrings: p.extras.includes('E'),
  facialHair: p.facialHair,
  shirt: p.shirt,
  scarf: p.extras.includes('A'),
  stripes: p.extras.includes('C'),
  tie: p.extras.includes('K'),
  skin: i % 5,
}))

/** The eleven traits a player can ask about. */
const ASKED = [
  (p) => p.gender,
  (p) => p.hairColor,
  (p) => p.hair,
  (p) => p.glasses,
  (p) => p.hat,
  (p) => p.earrings,
  (p) => p.facialHair !== null,
  (p) => p.shirt,
  (p) => p.scarf,
  (p) => p.stripes,
  (p) => p.tie,
]

/** How many of the eleven asked traits differ between two people. */
export function distance(a, b) {
  return ASKED.filter((f) => f(a) !== f(b)).length
}

const HATS = ['bere', 'kasket', 'fotr']

/** Variety that is never asked about: face shape, hat style, round or square frames. */
export function lookOf(p, i) {
  const hatIx = PEOPLE.slice(0, i).filter((q) => q.hat).length
  return { face: (i * 7) % 3, hat: HATS[hatIx % 3], glasses: i % 2 === 0 }
}
