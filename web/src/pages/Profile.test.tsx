import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { AuthProvider } from '../lib/auth'
import type { AvatarDto, UserDto } from '../lib/types'
import { ToastProvider } from '../ui/Toast'
import Profile from './Profile'

const baseUser: UserDto = { id: 'u1', username: 'ali', tag: 4821, avatar: { kind: 'none', value: null } }

function mockServer(initial: AvatarDto) {
  let avatar = initial
  const fetch = vi.fn(async (url: string, init?: RequestInit) => {
    const method = init?.method ?? 'GET'
    if (url.endsWith('/api/auth/refresh') && method === 'POST') return Response.json({ token: 't', user: { ...baseUser, avatar } })
    if (url.endsWith('/api/me/avatar/preset') && method === 'PUT') {
      avatar = { kind: 'preset', value: JSON.parse(init!.body as string).key }
      return Response.json({ ...baseUser, avatar })
    }
    if (url.endsWith('/api/me/avatar') && method === 'DELETE') {
      avatar = { kind: 'none', value: null }
      return Response.json({ ...baseUser, avatar })
    }
    return Response.json({ error: 'unexpected' }, { status: 500 })
  })
  vi.stubGlobal('fetch', fetch)
  return fetch
}

function renderPage() {
  localStorage.setItem('funbox.token', 't')
  render(
    <AuthProvider>
      <ToastProvider>
        <MemoryRouter>
          <Profile />
        </MemoryRouter>
      </ToastProvider>
    </AuthProvider>,
  )
}

afterEach(() => vi.unstubAllGlobals())

describe('Profile', () => {
  it('picks a preset avatar and marks it selected', async () => {
    const fetch = mockServer({ kind: 'none', value: null })
    renderPage()

    await userEvent.click(await screen.findByRole('button', { name: 'Avatar 7' }))

    await waitFor(() => expect(screen.getByRole('button', { name: 'Avatar 7' })).toHaveAttribute('aria-pressed', 'true'))
    const put = fetch.mock.calls.find(([, init]) => init?.method === 'PUT')!
    expect(JSON.parse(put[1]!.body as string)).toEqual({ key: 'a07' })
  })

  it('removing the photo falls back to initials', async () => {
    mockServer({ kind: 'preset', value: 'a03' })
    renderPage()

    await userEvent.click(await screen.findByRole('button', { name: 'Fotoğrafı kaldır' }))

    await waitFor(() => expect(screen.queryByRole('button', { name: 'Fotoğrafı kaldır' })).not.toBeInTheDocument())
    expect(screen.getByTestId('profile-avatar')).toHaveTextContent('A')
  })
})
