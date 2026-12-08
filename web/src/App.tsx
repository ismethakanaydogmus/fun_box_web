import type { ReactNode } from 'react'
import { BrowserRouter, Navigate, Route, Routes } from 'react-router'
import { AuthProvider, useAuth } from './lib/auth'
import Login from './pages/Login'
import Register from './pages/Register'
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

function HomePlaceholder() {
  const { user, logout } = useAuth()
  return (
    <main className="p-6">
      <p>Merhaba {user?.username}</p>
      <button onClick={logout}>Çıkış yap</button>
    </main>
  )
}

export default function App() {
  return (
    <ServerGate>
      <AuthProvider>
        <ToastProvider>
          <BrowserRouter>
            <Routes>
              <Route path="/giris" element={<GuestOnly><Login /></GuestOnly>} />
              <Route path="/kayit" element={<GuestOnly><Register /></GuestOnly>} />
              <Route path="/" element={<RequireAuth><HomePlaceholder /></RequireAuth>} />
              <Route path="*" element={<Navigate to="/" replace />} />
            </Routes>
          </BrowserRouter>
        </ToastProvider>
      </AuthProvider>
    </ServerGate>
  )
}
