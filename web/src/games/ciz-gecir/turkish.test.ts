import { expect, it } from 'vitest'
import { genitive } from './turkish'

it('adds the genitive suffix by vowel harmony', () => {
  expect(['ayse', 'can', 'veli', 'burak', 'ömer', 'doğu', 'ünal', 'Zeynep', 'Ozan', 'Ümit', 'Su', 'x'].map(genitive)).toEqual([
    "ayse'nin", "can'ın", "veli'nin", "burak'ın", "ömer'in", "doğu'nun", "ünal'ın", "Zeynep'in", "Ozan'ın", "Ümit'in", "Su'nun", "x'in",
  ])
})
