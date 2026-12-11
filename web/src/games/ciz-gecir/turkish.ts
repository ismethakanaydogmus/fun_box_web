/** "ayse" → "ayse'nin", "can" → "can'ın", "doğu" → "doğu'nun": the genitive suffix by vowel harmony. */
export function genitive(name: string) {
  const lower = name.toLocaleLowerCase('tr-TR')
  const last = [...lower].filter((ch) => 'aeıioöuü'.includes(ch)).at(-1) ?? 'e'
  const vowel = 'aı'.includes(last) ? 'ı' : 'ou'.includes(last) ? 'u' : 'öü'.includes(last) ? 'ü' : 'i'
  const endsInVowel = 'aeıioöuü'.includes(lower.at(-1) ?? '')
  return `${name}'${endsInVowel ? 'n' : ''}${vowel}n`
}
