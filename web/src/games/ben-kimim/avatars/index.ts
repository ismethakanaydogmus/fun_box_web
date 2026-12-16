import catalog from './catalog.json'

export type BkAvatar = (typeof catalog)[number]

const files = import.meta.glob<string>('./*.svg', { eager: true, query: '?url&no-inline', import: 'default' })

export const AVATARS: BkAvatar[] = catalog
const byId = new Map(AVATARS.map((a) => [a.id, a]))

export const avatarSrc = (id: string): string => files[`./${id}.svg`] ?? ''
export const avatarName = (id: string): string => byId.get(id)?.name ?? id
