/** "ayse" → "ayse'de", "can" → "can'da", "burak" → "burak'ta": the locative suffix by vowel harmony. */
export function locative(name: string) {
  const lower = name.toLocaleLowerCase('tr-TR')
  const vowels = [...lower].filter((ch) => 'aeıioöuü'.includes(ch))
  const back = 'aıou'.includes(vowels.at(-1) ?? 'e')
  const hard = 'fstkçşhp'.includes(lower.at(-1) ?? '')
  return `${name}'${hard ? 't' : 'd'}${back ? 'a' : 'e'}`
}
