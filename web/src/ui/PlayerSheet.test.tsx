import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, expect, it, vi } from 'vitest'
import { fakeRealtime, renderWith, user } from '../test/fakes'
import { PlayerSheet } from './PlayerSheet'

afterEach(() => vi.unstubAllGlobals())

it('shows a pending request as pending, not as friends', async () => {
  vi.stubGlobal('fetch', vi.fn(async (url: string, init?: RequestInit) => {
    if (url.endsWith('/api/auth/refresh')) return Response.json({ token: 't', user: user('ali', 4821) })
    if (url.endsWith('/api/friends')) return Response.json({ friends: [], incoming: [], outgoing: [] })
    if (init?.method === 'POST') return Response.json({ result: 'AlreadyPending' })
    return Response.json({ error: 'unexpected' }, { status: 500 })
  }))
  render(renderWith(<PlayerSheet player={user('veli', 1234)} onClose={() => {}} />, { rt: fakeRealtime() }))

  await userEvent.click(await screen.findByRole('button', { name: 'Arkadaş ekle' }))

  expect(await screen.findByText('İstek zaten bekliyor')).toBeInTheDocument()
  expect(screen.queryByText('Arkadaşsınız')).not.toBeInTheDocument()
})
