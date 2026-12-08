import type { ReactNode } from 'react'
import { Link } from 'react-router'
import { useAuth } from '../lib/auth'
import { Avatar } from './Avatar'
import { Logo } from './Logo'

/** Page frame for signed-in screens: wordmark home link, friends and profile on the right. */
export function Shell({ children, actions }: { children: ReactNode; actions?: ReactNode }) {
  const { user } = useAuth()
  return (
    <div className="mx-auto flex min-h-dvh max-w-md flex-col px-5 pb-10">
      <header className="flex items-center justify-between py-4">
        <Link to="/" aria-label="Ana sayfa">
          <Logo size="sm" />
        </Link>
        <nav className="flex items-center gap-3">
          {actions}
          {user && (
            <Link to="/profil" aria-label="Profil" className="rounded-full">
              <Avatar user={user} size={40} />
            </Link>
          )}
        </nav>
      </header>
      <main className="flex flex-1 flex-col gap-6">{children}</main>
    </div>
  )
}
