/** "ayse" → "ayse'de", "can" → "can'da", "burak" → "burak'ta": the locative suffix by vowel harmony. */
export function locative(name: string) {
  const lower = name.toLocaleLowerCase('tr-TR')
  const vowels = [...lower].filter((ch) => 'aeıioöuü'.includes(ch))
  const back = 'aıou'.includes(vowels.at(-1) ?? 'e')
  const hard = 'fstkçşhp'.includes(lower.at(-1) ?? '')
  return `${name}'${hard ? 't' : 'd'}${back ? 'a' : 'e'}`
}

/** "Zeynep" → "Zeynep'miş", "Mustafa" → "Mustafa'ymış", "Oğuz" → "Oğuz'muş": the "-mIş" suffix by vowel harmony. */
export function evidential(name: string) {
  const lower = name.toLocaleLowerCase('tr-TR')
  const last = [...lower].filter((ch) => 'aeıioöuü'.includes(ch)).at(-1) ?? 'e'
  const vowel = 'aı'.includes(last) ? 'ı' : 'ou'.includes(last) ? 'u' : 'öü'.includes(last) ? 'ü' : 'i'
  const endsInVowel = 'aeıioöuü'.includes(lower.at(-1) ?? '')
  return `${name}'${endsInVowel ? 'y' : ''}m${vowel}ş`
}
