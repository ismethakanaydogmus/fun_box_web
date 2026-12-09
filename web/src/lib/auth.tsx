import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from 'react'
import { TOKEN_KEY, apiFetch, json, setUnauthorizedHandler } from './api'
import type { AuthResponse, UserDto } from './types'

interface AuthState {
  user: UserDto | null
  token: string | null
  /** True while the stored token is being checked on app start. */
  loading: boolean
  login(username: string, password: string): Promise<void>
  register(username: string, password: string): Promise<void>
  logout(): void
  setUser(user: UserDto): void
}

const AuthContext = createContext<AuthState | null>(null)

export function AuthProvider({ children }: { children: ReactNode }) {
  const [token, setToken] = useState(() => localStorage.getItem(TOKEN_KEY))
  const [user, setUser] = useState<UserDto | null>(null)
  const [loading, setLoading] = useState(() => localStorage.getItem(TOKEN_KEY) !== null)

  const logout = useCallback(() => {
    localStorage.removeItem(TOKEN_KEY)
    setToken(null)
    setUser(null)
  }, [])

  useEffect(() => {
    setUnauthorizedHandler(logout)
    return () => setUnauthorizedHandler(null)
  }, [logout])

  const accept = useCallback((res: AuthResponse) => {
    localStorage.setItem(TOKEN_KEY, res.token)
    setToken(res.token)
    setUser(res.user)
    setLoading(false)
  }, [])

  // On start, trade the stored token for a fresh one: tokens last a week, so regular visitors stay signed in.
  useEffect(() => {
    if (!token || user) return
    let cancelled = false
    apiFetch<AuthResponse>('/api/auth/refresh', { method: 'POST' })
      .then((res) => !cancelled && accept(res))
      .catch(() => {})
      .finally(() => !cancelled && setLoading(false))
    return () => {
      cancelled = true
    }
  }, [token, user, accept])

  const value = useMemo<AuthState>(
    () => ({
      user,
      token,
      loading,
      logout,
      setUser,
      login: async (username, password) =>
        accept(await apiFetch<AuthResponse>('/api/auth/login', { method: 'POST', ...json({ username, password }) })),
      register: async (username, password) =>
        accept(await apiFetch<AuthResponse>('/api/auth/register', { method: 'POST', ...json({ username, password }) })),
    }),
    [user, token, loading, logout, accept],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

export function useAuth(): AuthState {
  const ctx = useContext(AuthContext)
  if (!ctx) throw new Error('useAuth must be used inside AuthProvider')
  return ctx
}
