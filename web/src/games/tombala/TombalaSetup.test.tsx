import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { fakeRealtime, renderWith } from '../../test/fakes'
import { me, setupView, ticket } from './fixtures'
import { TombalaSetup } from './TombalaSetup'

beforeEach(() => vi.stubGlobal('fetch', vi.fn(async () => Response.json(me))))
afterEach(() => vi.unstubAllGlobals())

it('takes and removes cards', async () => {
  const rt = fakeRealtime()
  render(renderWith(<TombalaSetup view={setupView()} />, { rt }))

  await userEvent.click(screen.getByRole('button', { name: 'Kart al' }))
  await userEvent.click(screen.getByRole('button', { name: '1. kartı çıkar' }))

  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'addCard', {})
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'removeCard', { index: 0 })
})

it('stops at six cards', () => {
  render(renderWith(<TombalaSetup view={setupView({ myCards: Array(6).fill(ticket) })} />, { rt: fakeRealtime() }))
  expect(screen.getByRole('button', { name: 'Kart al' })).toBeDisabled()
  expect(screen.getByText('En fazla 6 kart')).toBeInTheDocument()
})

it('only the host starts the draw', async () => {
  const rt = fakeRealtime()
  const { unmount } = render(renderWith(<TombalaSetup view={setupView()} />, { rt }))
  expect(screen.queryByRole('button', { name: 'Çekilişi başlat' })).not.toBeInTheDocument()
  unmount()

  render(renderWith(<TombalaSetup view={setupView({ isHost: true })} />, { rt }))
  await userEvent.click(screen.getByRole('button', { name: 'Çekilişi başlat' }))
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'begin', {})
})

it('shows the server message when an action is refused', async () => {
  const rt = fakeRealtime({ invoke: vi.fn().mockResolvedValue('Başlamak için en az iki kişi kart almalı.') })
  render(renderWith(<TombalaSetup view={setupView({ isHost: true, myCards: [] })} />, { rt }))

  await userEvent.click(screen.getByRole('button', { name: 'Çekilişi başlat' }))

  expect(await screen.findByText('Başlamak için en az iki kişi kart almalı.')).toBeInTheDocument()
})
