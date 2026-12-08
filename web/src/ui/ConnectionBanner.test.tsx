import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { expect, it, vi } from 'vitest'
import { fakeRealtime, renderWith } from '../test/fakes'
import { ConnectionBanner } from './ConnectionBanner'

it('says it is reconnecting', () => {
  render(renderWith(<ConnectionBanner />, { rt: fakeRealtime({ status: 'reconnecting' }) }))
  expect(screen.getByRole('status')).toHaveTextContent('Bağlantı yeniden kuruluyor')
})

it('offers a manual reconnect when offline', async () => {
  const reconnect = vi.fn()
  render(renderWith(<ConnectionBanner />, { rt: fakeRealtime({ status: 'offline', reconnect }) }))
  await userEvent.click(screen.getByRole('button', { name: 'Yeniden bağlan' }))
  expect(reconnect).toHaveBeenCalled()
})

it('is hidden while connected', () => {
  render(renderWith(<ConnectionBanner />, { rt: fakeRealtime({ status: 'connected' }) }))
  expect(screen.queryByRole('status')).not.toBeInTheDocument()
})
