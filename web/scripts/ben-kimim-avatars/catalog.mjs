// The 64 Ben Kimim people. One row each: name, age, hair, hair colour, extras.
// Extras: G glasses, H hat, B beard, M mustache, E earrings. Women and men alternate in the final order (b01 woman,
// b02 man, ...); skin tone and shirt colour are dealt in turn so they spread evenly.

/** @typedef {{ id: string, name: string, gender: 'k'|'e', age: 'genc'|'yasli', hair: string, hairColor: string|null,
 *   glasses: boolean, hat: boolean, beard: boolean, mustache: boolean, earrings: boolean, skin: number, shirt: string }} Person */

const WOMEN = `
Zeynep   genc  uzun     kahve  GE
Elif     genc  topuz    sari   E
Ayşe     genc  kivircik siyah  GHE
Fatma    yasli topuz    beyaz  GE
Merve    genc  kisa     kizil  H
Selin    genc  uzun     sari   HE
Emine    yasli kisa     beyaz  G
Defne    genc  kivircik kizil  E
Ece      genc  uzun     siyah  G
Hatice   yasli kivircik beyaz  HE
Buse     genc  topuz    kahve  GE
Gizem    genc  kisa     sari   E
Nermin   yasli uzun     beyaz  E
Derya    genc  kivircik kahve  H
Leyla    yasli topuz    siyah  GE
Pınar    genc  uzun     kizil  GH
İrem     genc  kisa     siyah  GE
Necla    yasli kisa     beyaz  H
Melike   genc  topuz    kizil  -
Esra     genc  kivircik sari   GE
Sevgi    yasli uzun     kizil  GHE
Nazlı    genc  kisa     kahve  E
Hülya    yasli kivircik kahve  G
Damla    genc  uzun     sari   GH
Songül   yasli topuz    beyaz  E
Ebru     genc  kisa     kizil  GHE
Aslı     genc  kivircik siyah  E
Filiz    yasli uzun     beyaz  HE
Yasemin  genc  topuz    siyah  G
Canan    genc  uzun     kahve  HE
Sibel    genc  kisa     sari   GE
Gül      genc  kivircik kizil  GH
`

const MEN = `
Mehmet   genc  kisa     siyah  BM
Ahmet    genc  kisa     kahve  G
Mustafa  yasli kel      -      GM
Ali      genc  kivircik siyah  H
Can      genc  kisa     sari   E
Hasan    yasli kisa     beyaz  BMH
Emre     genc  uzun     kahve  B
Burak    genc  kisa     kizil  GH
Osman    yasli kel      -      B
Mert     genc  kivircik sari   M
Kerem    genc  kel      -      GB
Hüseyin  yasli kivircik beyaz  GM
Arda     genc  uzun     sari   HE
Tolga    genc  kisa     siyah  G
İbrahim  yasli kisa     siyah  BH
Serkan   genc  kivircik kahve  BM
Onur     genc  kisa     kizil  M
Rıza     yasli kel      -      M
Barış    genc  uzun     kizil  GB
Cem      genc  kisa     kahve  HM
Nihat    yasli uzun     beyaz  B
Kaan     genc  kivircik kizil  GE
Oğuz     genc  kel      -      BM
Kemal    yasli kisa     beyaz  G
Selim    genc  kisa     sari   BH
Orhan    yasli kivircik kahve  HM
Tarık    genc  kisa     siyah  GBM
Halil    yasli kisa     beyaz  BM
Efe      genc  kivircik siyah  HE
Volkan   genc  uzun     sari   G
Sinan    genc  kisa     kizil  B
Murat    genc  kivircik kahve  GH
`

const SHIRTS = ['brick', 'felt', 'mustard', 'plum', 'sea', 'olive']

function rows(table, gender) {
  return table
    .trim()
    .split('\n')
    .map((row) => {
      const [name, age, hair, color, extras] = row.trim().split(/\s+/)
      return { name, gender, age, hair, hairColor: color === '-' ? null : color, extras }
    })
}

const women = rows(WOMEN, 'k')
const men = rows(MEN, 'e')

/** @type {Person[]} */
export const PEOPLE = women.flatMap((w, i) => [w, men[i]]).map((p, i) => ({
  id: `b${String(i + 1).padStart(2, '0')}`,
  name: p.name,
  gender: p.gender,
  age: p.age,
  hair: p.hair,
  hairColor: p.hairColor,
  glasses: p.extras.includes('G'),
  hat: p.extras.includes('H'),
  beard: p.extras.includes('B'),
  mustache: p.extras.includes('M'),
  earrings: p.extras.includes('E'),
  skin: i % 5,
  shirt: SHIRTS[(i * 5 + Math.floor(i / 6)) % 6],
}))

const HATS = ['bere', 'kasket', 'fotr']

/** Variety that is never asked about: face shape, hat style, round or square frames. */
export function lookOf(p, i) {
  const hatIx = PEOPLE.slice(0, i).filter((q) => q.hat).length
  return { face: (i * 7) % 3, hat: HATS[hatIx % 3], glasses: i % 2 === 0 }
}
