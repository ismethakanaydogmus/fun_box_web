import type { ReactNode } from 'react'
import { BrowserRouter, Navigate, Route, Routes } from 'react-router'
import { AuthProvider, useAuth } from './lib/auth'
import { RealtimeProvider, useRealtime } from './lib/realtime'
import Friends from './pages/Friends'
import Home from './pages/Home'
import Login from './pages/Login'
import Profile from './pages/Profile'
import Register from './pages/Register'
import Room from './pages/Room'
import { Button } from './ui/Button'
import { ConnectionBanner } from './ui/ConnectionBanner'
import { InviteToasts } from './ui/InviteToast'
import { ServerGate } from './ui/ServerWaking'
import { ToastProvider } from './ui/Toast'

function RequireAuth({ children }: { children: ReactNode }) {
  const { token, user, loading } = useAuth()
  if (!token) return <Navigate to="/giris" replace />
  if (loading || !user) return null
  return children
}

function GuestOnly({ children }: { children: ReactNode }) {
  const { token } = useAuth()
  return token ? <Navigate to="/" replace /> : children
}

/** Signed-in chrome: invites everywhere, and a takeover screen when another device connects. */
function SignedIn({ children }: { children: ReactNode }) {
  const { status, reconnect } = useRealtime()
  if (status === 'replaced')
    return (
      <main className="mx-auto flex min-h-dvh max-w-md flex-col justify-center gap-4 px-5">
        <h1 className="text-3xl font-bold">Başka bir cihazdan bağlandın</h1>
        <p className="text-ink-soft">Hesabın aynı anda tek bir cihazda açık olabilir. Buradan devam edersen diğer cihazın bağlantısı kesilir.</p>
        <Button variant="primary" onClick={reconnect}>
          Burada devam et
        </Button>
      </main>
    )
  return (
    <>
      <ConnectionBanner />
      <InviteToasts />
      {children}
    </>
  )
}

const authed = (page: ReactNode) => (
  <RequireAuth>
    <SignedIn>{page}</SignedIn>
  </RequireAuth>
)

export default function App() {
  return (
    <ServerGate>
      <AuthProvider>
        <RealtimeProvider>
          <ToastProvider>
            <BrowserRouter>
              <Routes>
                <Route path="/giris" element={<GuestOnly><Login /></GuestOnly>} />
                <Route path="/kayit" element={<GuestOnly><Register /></GuestOnly>} />
                <Route path="/" element={authed(<Home />)} />
                <Route path="/profil" element={authed(<Profile />)} />
                <Route path="/arkadaslar" element={authed(<Friends />)} />
                <Route path="/oda/:code" element={authed(<Room />)} />
                <Route path="*" element={<Navigate to="/" replace />} />
              </Routes>
            </BrowserRouter>
          </ToastProvider>
        </RealtimeProvider>
      </AuthProvider>
    </ServerGate>
  )
}
