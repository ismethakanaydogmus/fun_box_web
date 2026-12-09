import { render, screen } from '@testing-library/react'
import { afterEach, expect, it, vi } from 'vitest'
import { AuthProvider, useAuth } from './auth'

function Who() {
  const { user, loading } = useAuth()
  return <p>{loading ? 'yükleniyor' : (user?.username ?? 'kimse')}</p>
}

afterEach(() => {
  vi.unstubAllGlobals()
  localStorage.clear()
})

it('swaps the stored token for a fresh one on start', async () => {
  localStorage.setItem('funbox.token', 'old')
  const fetch = vi.fn(async (url: string, init?: RequestInit) => {
    if (url.endsWith('/api/auth/refresh') && init?.method === 'POST')
      return Response.json({ token: 'new', user: { id: 'u1', username: 'ali', tag: 4821, avatar: { kind: 'none', value: null } } })
    return Response.json({ error: 'unexpected' }, { status: 500 })
  })
  vi.stubGlobal('fetch', fetch)

  render(
    <AuthProvider>
      <Who />
    </AuthProvider>,
  )

  expect(await screen.findByText('ali')).toBeInTheDocument()
  expect(localStorage.getItem('funbox.token')).toBe('new')
})
