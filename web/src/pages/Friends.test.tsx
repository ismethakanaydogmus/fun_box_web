import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { fakeRealtime, renderWith, user } from '../test/fakes'
import { parseNameTag } from './Friends'
import Friends from './Friends'

const me = user('ali', 4821)

function mockServer() {
  const fetch = vi.fn(async (url: string, init?: RequestInit) => {
    if (url.endsWith('/api/auth/refresh')) return Response.json({ token: 't', user: me })
    if (url.endsWith('/api/friends')) return Response.json({ friends: [], incoming: [], outgoing: [] })
    if (url.endsWith('/api/friends/requests') && init?.method === 'POST') return Response.json({ result: 'Sent' })
    return Response.json({ error: 'unexpected' }, { status: 500 })
  })
  vi.stubGlobal('fetch', fetch)
  return fetch
}

afterEach(() => vi.unstubAllGlobals())

describe('parseNameTag', () => {
  it('splits name and tag', () => expect(parseNameTag(' ali#4821 ')).toEqual({ username: 'ali', tag: 4821 }))
  it('rejects missing tag', () => expect(parseNameTag('ali')).toBeNull())
  it('rejects a three digit tag', () => expect(parseNameTag('ali#482')).toBeNull())
})

describe('Friends', () => {
  it('sends a request with username and tag', async () => {
    const fetch = mockServer()
    render(renderWith(<Friends />, { rt: fakeRealtime() }))

    await userEvent.type(await screen.findByLabelText('Arkadaş ekle'), 'veli#1234')
    await userEvent.click(screen.getByRole('button', { name: 'İstek gönder' }))

    await waitFor(() => expect(screen.getByText('İstek gönderildi')).toBeInTheDocument())
    const post = fetch.mock.calls.find(([url, init]) => url.endsWith('/api/friends/requests') && init?.method === 'POST')!
    expect(JSON.parse(post[1]!.body as string)).toEqual({ username: 'veli', tag: 1234 })
  })

  it('explains the format when the input has no tag', async () => {
    mockServer()
    render(renderWith(<Friends />, { rt: fakeRealtime() }))

    await userEvent.type(await screen.findByLabelText('Arkadaş ekle'), 'veli')
    await userEvent.click(screen.getByRole('button', { name: 'İstek gönder' }))

    expect(await screen.findByText('Ad#ID biçiminde yaz, ör. hakan#4821')).toBeInTheDocument()
  })
})
