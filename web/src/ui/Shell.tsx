import type { ReactNode } from 'react'
import { Link, useLocation, useNavigate } from 'react-router'
import { useAuth } from '../lib/auth'
import { Avatar } from './Avatar'
import { Logo } from './Logo'

/** Page frame for signed-in screens: wordmark home link, friends and profile on the right. */
export function Shell({ children, actions }: { children: ReactNode; actions?: ReactNode }) {
  const { user } = useAuth()
  const location = useLocation()
  const navigate = useNavigate()
  // A link opened straight on this page (e.g. an invite) has no history to go back to: go home instead.
  const back = () => (location.key === 'default' ? navigate('/') : navigate(-1))
  return (
    <div className="mx-auto flex min-h-dvh max-w-md flex-col px-5 pb-10">
      <header className="flex items-center justify-between py-4">
        <div className="flex items-center gap-3">
          {location.pathname !== '/' && (
            <button
              type="button"
              onClick={back}
              aria-label="Geri"
              className="piece press grid size-11 place-items-center rounded-full bg-card text-ink"
            >
              <svg viewBox="0 0 24 24" className="size-5" fill="none" stroke="currentColor" strokeWidth="2.5" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
                <path d="M15 5l-7 7 7 7" />
              </svg>
            </button>
          )}
          <Link to="/" aria-label="Ana sayfa">
            <Logo size="sm" />
          </Link>
        </div>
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
