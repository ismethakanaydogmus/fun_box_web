import type { ReactNode } from 'react'
import { MemoryRouter, Route, Routes } from 'react-router'
import { vi } from 'vitest'
import { AuthProvider } from '../lib/auth'
import { RealtimeContext, type Realtime } from '../lib/realtime'
import type { RoomView, UserDto } from '../lib/types'
import { ToastProvider } from '../ui/Toast'

export const user = (name: string, tag = 1000): UserDto => ({
  id: `id-${name}`,
  username: name,
  tag,
  avatar: { kind: 'none', value: null },
})

export function fakeRealtime(overrides: Partial<Realtime> = {}): Realtime {
  return {
    status: 'connected',
    room: null,
    closedRoom: null,
    invites: [],
    friendStatus: {},
    friendsVersion: 0,
    invoke: vi.fn().mockResolvedValue('ok') as Realtime['invoke'],
    dismissInvite: vi.fn(),
    reconnect: vi.fn(),
    ...overrides,
  }
}

export function roomView(code: string, players: { u: UserDto; host?: boolean; connected?: boolean }[]): RoomView {
  return {
    code,
    players: players.map((p) => ({ user: p.u, isHost: !!p.host, connected: p.connected ?? true })),
    selectedGame: null,
    phase: 'lobby',
    game: null,
    version: 1,
  }
}

/** Renders `ui` at `path` with auth (signed in as `me`), toasts and a fake realtime. */
export function renderWith(ui: ReactNode, { rt, path = '/', route = '/' }: { rt: Realtime; path?: string; route?: string }) {
  localStorage.setItem('funbox.token', 't')
  return (
    <AuthProvider>
      <ToastProvider>
        <RealtimeContext.Provider value={rt}>
          <MemoryRouter initialEntries={[path]}>
            <Routes>
              <Route path={route} element={ui} />
              <Route path="*" element={<p>başka sayfa</p>} />
            </Routes>
          </MemoryRouter>
        </RealtimeContext.Provider>
      </ToastProvider>
    </AuthProvider>
  )
}
