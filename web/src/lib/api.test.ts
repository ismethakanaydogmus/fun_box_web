import { afterEach, describe, expect, it, vi } from 'vitest'
import { ApiError, apiFetch } from './api'

function respond(status: number, body: unknown) {
  return vi.fn().mockResolvedValue(
    new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } }),
  )
}

afterEach(() => vi.unstubAllGlobals())

describe('apiFetch', () => {
  it('throws ApiError carrying the server message', async () => {
    vi.stubGlobal('fetch', respond(409, { error: 'Bu kullanıcı adı alınmış' }))

    const err = (await apiFetch('/api/auth/register', { method: 'POST' }).catch((e: unknown) => e)) as ApiError

    expect(err).toBeInstanceOf(ApiError)
    expect(err.status).toBe(409)
    expect(err.message).toBe('Bu kullanıcı adı alınmış')
  })

  it('sends the stored token as a bearer header', async () => {
    const fetch = respond(200, { ok: true })
    vi.stubGlobal('fetch', fetch)
    localStorage.setItem('funbox.token', 'abc')

    await apiFetch('/api/me')

    const headers = new Headers(fetch.mock.calls[0][1].headers)
    expect(headers.get('Authorization')).toBe('Bearer abc')
  })

  it('returns undefined for 204 responses', async () => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(new Response(null, { status: 204 })))
    await expect(apiFetch('/api/friends/x', { method: 'DELETE' })).resolves.toBeUndefined()
  })
})
