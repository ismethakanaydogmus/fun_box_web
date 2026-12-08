const files = import.meta.glob<string>('./*.svg', { eager: true, query: '?url', import: 'default' })

export const AVATAR_KEYS: string[] = Array.from({ length: 24 }, (_, i) => `a${String(i + 1).padStart(2, '0')}`)

export function avatarSrc(key: string): string | undefined {
  return files[`./${key}.svg`]
}
