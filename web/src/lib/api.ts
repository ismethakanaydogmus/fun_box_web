export const API_URL: string = import.meta.env.VITE_API_URL ?? 'http://localhost:5080'
export const TOKEN_KEY = 'funbox.token'

export class ApiError extends Error {
  readonly status: number
  constructor(status: number, message: string) {
    super(message)
    this.status = status
  }
}

/** Called when the server rejects our token, so the app can sign out. */
let onUnauthorized: (() => void) | null = null
export function setUnauthorizedHandler(handler: (() => void) | null) {
  onUnauthorized = handler
}

export async function apiFetch<T>(path: string, init: RequestInit = {}): Promise<T> {
  const headers = new Headers(init.headers)
  const token = localStorage.getItem(TOKEN_KEY)
  if (token) headers.set('Authorization', `Bearer ${token}`)
  if (init.body && !(init.body instanceof FormData) && !headers.has('Content-Type'))
    headers.set('Content-Type', 'application/json')

  let res: Response
  try {
    res = await fetch(API_URL + path, { ...init, headers })
  } catch {
    throw new ApiError(0, 'Sunucuya ulaşılamadı. İnternet bağlantını kontrol et.')
  }

  if (res.status === 401 && token) onUnauthorized?.()
  if (!res.ok) {
    const body = await res.json().catch(() => null)
    const message = body?.error ?? (res.status === 429 ? 'Çok fazla deneme yaptın, biraz bekle.' : 'Bir şeyler ters gitti, tekrar dene.')
    throw new ApiError(res.status, message)
  }
  if (res.status === 204) return undefined as T
  return (await res.json()) as T
}

export const json = (body: unknown): RequestInit => ({ body: JSON.stringify(body) })

/** Resolves once the server answers /health (Render free instances sleep and take ~1 min to wake). */
export async function waitForServer(signal?: AbortSignal): Promise<void> {
  while (!signal?.aborted) {
    try {
      const res = await fetch(API_URL + '/health', { signal })
      if (res.ok) return
    } catch {
      // still waking up
    }
    await new Promise((r) => setTimeout(r, 2000))
  }
}
