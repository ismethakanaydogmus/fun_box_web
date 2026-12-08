import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { AuthProvider } from '../lib/auth'
import Register from './Register'

function mockAvailability(available: boolean) {
  vi.stubGlobal(
    'fetch',
    vi.fn(async (url: string) => {
      if (url.includes('/username-available'))
        return new Response(JSON.stringify({ available, valid: true }), { status: 200 })
      return new Response(JSON.stringify({ error: 'unexpected' }), { status: 500 })
    }),
  )
}

function renderPage() {
  render(
    <AuthProvider>
      <MemoryRouter>
        <Register />
      </MemoryRouter>
    </AuthProvider>,
  )
}

afterEach(() => vi.unstubAllGlobals())

describe('Register', () => {
  it('shows the taken message and disables submit when the username is unavailable', async () => {
    mockAvailability(false)
    renderPage()

    await userEvent.type(screen.getByLabelText('Kullanıcı adı'), 'ali')

    expect(await screen.findByText('Bu kullanıcı adı alınmış', {}, { timeout: 2000 })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Kayıt ol' })).toBeDisabled()
  })

  it('shows an error when passwords do not match', async () => {
    mockAvailability(true)
    renderPage()

    await userEvent.type(screen.getByLabelText('Kullanıcı adı'), 'ali')
    await userEvent.type(screen.getByLabelText('Şifre'), 'secret1')
    await userEvent.type(screen.getByLabelText('Şifre tekrar'), 'secret2')
    await userEvent.click(screen.getByRole('button', { name: 'Kayıt ol' }))

    expect(await screen.findByText('Şifreler eşleşmiyor')).toBeInTheDocument()
  })
})
