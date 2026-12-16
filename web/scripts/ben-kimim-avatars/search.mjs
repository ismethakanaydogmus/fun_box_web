// Finds the Ben Kimim pool: 64 people, exact trait counts, every pair differs in at least four of the eleven asked
// traits. Seeded simulated annealing over trait columns; prints the WOMEN and MEN tables for catalog.mjs.
// Run once: node web/scripts/ben-kimim-avatars/search.mjs [seed]. The result is frozen in catalog.mjs.
const MIN = 4
const N = 64

const COLORS = ['siyah', 'kahve', 'sari', 'kizil', 'beyaz']
const STYLES = ['kisa', 'uzun', 'kivircik', 'topuz']
const SHIRTS = ['kirmizi', 'yesil', 'mavi', 'hardal']

function search(seed) {
  let s = seed >>> 0
  const rnd = () => ((s = (s + 0x6d2b79f5) >>> 0), (((s ^ (s >>> 15)) * (1 | s)) >>> 0) / 4294967296)
  const shuffle = (a) => {
    for (let i = a.length - 1; i > 0; i--) {
      const j = Math.floor(rnd() * (i + 1))
      ;[a[i], a[j]] = [a[j], a[i]]
    }
    return a
  }
  const col = (counts) => shuffle(counts.flatMap((c, v) => Array(c).fill(v)))
  const g = Array.from({ length: N }, (_, i) => (i < 32 ? 0 : 1)) // 0..31 women, 32..63 men
  const FACIAL = 9
  const cols = [
    col([13, 13, 13, 13, 12]), // 0 hair colour
    col([16, 16, 16, 16]), // 1 hair style (3 = topuz)
    col([32, 32]), // 2 glasses
    col([32, 32]), // 3 hat
    col([32, 32]), // 4 earrings
    col([16, 16, 16, 16]), // 5 shirt
    col([32, 32]), // 6 scarf
    col([32, 32]), // 7 stripes
    col([32, 32]), // 8 tie
    [...Array(32).fill(0), ...shuffle([...Array(16).fill(0), ...Array(16).fill(1)])], // 9 facial hair, men only
  ]
  const K = cols.length
  const D = Array.from({ length: N }, () => new Int8Array(N))
  for (let i = 0; i < N; i++)
    for (let j = 0; j < N; j++)
      if (i !== j) {
        let d = g[i] !== g[j] ? 1 : 0
        for (const c of cols) d += c[i] !== c[j] ? 1 : 0
        D[i][j] = d
      }
  const pen = (i) => (cols[1][i] === 3 && cols[3][i] === 1 ? 20 : 0)
  const short = (d) => Math.max(0, MIN - d)
  let cost = 0
  for (let i = 0; i < N; i++) {
    cost += pen(i)
    for (let j = i + 1; j < N; j++) cost += short(D[i][j])
  }
  let T = 2
  for (let step = 0; step < 20_000_000 && cost > 0; step++) {
    const k = Math.floor(rnd() * K)
    const c = cols[k]
    const i = Math.floor(rnd() * N)
    const j = Math.floor(rnd() * N)
    if (i === j || c[i] === c[j]) continue
    if (k === FACIAL && (!g[i] || !g[j])) continue
    const a = c[i]
    const b = c[j]
    let delta = -pen(i) - pen(j)
    for (let x = 0; x < N; x++) {
      if (x === i || x === j) continue
      const di = D[i][x] + (c[x] !== b ? 1 : 0) - (c[x] !== a ? 1 : 0)
      const dj = D[j][x] + (c[x] !== a ? 1 : 0) - (c[x] !== b ? 1 : 0)
      delta += short(di) - short(D[i][x]) + short(dj) - short(D[j][x])
    }
    c[i] = b
    c[j] = a
    delta += pen(i) + pen(j)
    if (delta <= 0 || rnd() < Math.exp(-delta / T)) {
      for (let x = 0; x < N; x++) {
        if (x === i || x === j) continue
        const di = D[i][x] + (c[x] !== b ? 1 : 0) - (c[x] !== a ? 1 : 0)
        const dj = D[j][x] + (c[x] !== a ? 1 : 0) - (c[x] !== b ? 1 : 0)
        D[i][x] = D[x][i] = di
        D[j][x] = D[x][j] = dj
      }
      cost += delta
    } else {
      c[i] = a
      c[j] = b
    }
    T = Math.max(0.05, T * 0.9999995)
  }
  return { cost, cols }
}

function table(cols, from, men) {
  let beards = 0
  const lines = []
  for (let i = from; i < from + 32; i++) {
    const extras =
      ['G', 'H', 'E'].filter((_, n) => cols[2 + n][i]).join('') +
      ['A', 'C', 'K'].filter((_, n) => cols[6 + n][i]).join('')
    const facial = men && cols[9][i] ? (beards++ % 2 === 0 ? 'sakal' : 'biyik') : '-'
    lines.push(
      [STYLES[cols[1][i]].padEnd(9), COLORS[cols[0][i]].padEnd(6), SHIRTS[cols[5][i]].padEnd(8), facial.padEnd(6), extras || '-'].join(
        ' ',
      ),
    )
  }
  return lines.join('\n')
}

let seed = Number(process.argv[2] ?? 1)
for (;;) {
  const { cost, cols } = search(seed)
  if (cost === 0) {
    console.log(`// seed ${seed}\nWOMEN\n${table(cols, 0, false)}\nMEN\n${table(cols, 32, true)}`)
    break
  }
  console.error(`seed ${seed}: cost ${cost}, trying the next seed`)
  seed++
}
