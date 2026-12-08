import { avatarSrc } from '../assets/avatars'
import type { UserDto } from '../lib/types'

const palette = ['bg-felt', 'bg-brick', 'bg-mustard', 'bg-plum', 'bg-sea', 'bg-olive']

export function Avatar({ user, size = 48, dim = false }: { user: UserDto; size?: number; dim?: boolean }) {
  const { kind, value } = user.avatar
  const src = kind === 'upload' ? value : kind === 'preset' && value ? avatarSrc(value) : undefined
  const style = { width: size, height: size }
  const base = `shrink-0 rounded-full border-2 border-ink ${dim ? 'opacity-40 grayscale' : ''}`

  if (src) return <img src={src} alt="" style={style} className={`${base} bg-card object-cover`} />

  return (
    <span
      aria-hidden
      style={{ ...style, fontSize: size * 0.42 }}
      className={`${base} ${palette[user.tag % palette.length]} inline-flex items-center justify-center font-display font-bold text-card`}
    >
      {user.username.charAt(0).toLocaleUpperCase('tr-TR')}
    </span>
  )
}
