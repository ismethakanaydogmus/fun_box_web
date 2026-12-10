import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { fakeRealtime, renderWith, user } from '../../test/fakes'
import { me, seats, setupView } from './fixtures'
import { SonKartSetup } from './SonKartSetup'

beforeEach(() => vi.stubGlobal('fetch', vi.fn(async () => Response.json({ token: 't', user: me }))))
afterEach(() => vi.unstubAllGlobals())

const btn = (name: string) => screen.getByRole('button', { name })

it('host picks how the game ends', async () => {
  const rt = fakeRealtime()
  render(renderWith(<SonKartSetup view={setupView({ isHost: true })} />, { rt }))
  for (const n of ['Tek el', '200 puan', '300 puan', '500 puan']) expect(btn(n)).toBeInTheDocument()
  expect(btn('300 puan')).toHaveAttribute('aria-pressed', 'true')
  await userEvent.click(btn('Tek el'))
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'settings', { target: 0, stacking: true })
})

it('host turns stacking off', async () => {
  const rt = fakeRealtime()
  render(renderWith(<SonKartSetup view={setupView({ isHost: true })} />, { rt }))
  expect(btn('Üst üste koyma')).toHaveAttribute('aria-pressed', 'true')
  await userEvent.click(btn('Üst üste koyma'))
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'settings', { target: 300, stacking: false })
})

it('host starts; not with fewer than two seated', async () => {
  const rt = fakeRealtime()
  const { rerender } = render(renderWith(<SonKartSetup view={setupView({ isHost: true })} />, { rt }))
  await userEvent.click(btn('Oyunu başlat'))
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'begin', {})
  rerender(renderWith(<SonKartSetup view={setupView({ isHost: true, seats: seats().slice(0, 1) })} />, { rt }))
  expect(btn('Oyunu başlat')).toBeDisabled()
  expect(screen.getByText('En az 2 oyuncu gerekli')).toBeInTheDocument()
})

it('with more than ten people the host chooses who sits', async () => {
  const rt = fakeRealtime()
  const many = Array.from({ length: 12 }, (_, i) => user(`kisi${i}`, 100 + i))
  const seated = many.slice(0, 10).map((u) => ({ user: u, cards: 0, total: 0, connected: true, lastCard: false }))
  render(renderWith(<SonKartSetup view={setupView({ isHost: true, candidates: many, seats: seated })} />, { rt }))
  const list = screen.getByRole('list', { name: 'Oyuncular' })
  expect(within(list).getByRole('button', { name: 'kisi0' })).toHaveAttribute('aria-pressed', 'true')
  expect(within(list).getByRole('button', { name: 'kisi11' })).toHaveAttribute('aria-pressed', 'false')
  expect(screen.getByText('10/10 oturuyor')).toBeInTheDocument()
  await userEvent.click(within(list).getByRole('button', { name: 'kisi0' }))
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'seat', { user: many[0].id, seated: false })
})

it('no player list for ten or fewer', () => {
  render(renderWith(<SonKartSetup view={setupView({ isHost: true })} />, { rt: fakeRealtime() }))
  expect(screen.queryByRole('list', { name: 'Oyuncular' })).not.toBeInTheDocument()
})

it('others watch the choices', () => {
  render(renderWith(<SonKartSetup view={setupView({ settings: { target: 500, stacking: false } })} />, { rt: fakeRealtime() }))
  expect(btn('500 puan')).toHaveAttribute('aria-pressed', 'true')
  expect(btn('500 puan')).toBeDisabled()
  expect(btn('Üst üste koyma')).toHaveAttribute('aria-pressed', 'false')
  expect(screen.queryByRole('button', { name: 'Oyunu başlat' })).not.toBeInTheDocument()
  expect(screen.getByText('Oda sahibi ayarlıyor, başlatınca oyun başlar.')).toBeInTheDocument()
})

it('explains the game in one line', () => {
  render(renderWith(<SonKartSetup view={setupView()} />, { rt: fakeRealtime() }))
  expect(
    screen.getByText('Ortadaki kartla rengi ya da sayıyı eşle, elini ilk sen bitir. Tek kartın kalınca Son kart! demeyi unutma.'),
  ).toBeInTheDocument()
})

it('shows the list while someone is left standing, so the host can seat them again', () => {
  const seated = seats().slice(0, 3)
  render(renderWith(<SonKartSetup view={setupView({ isHost: true, seats: seated })} />, { rt: fakeRealtime() }))
  const list = screen.getByRole('list', { name: 'Oyuncular' })
  expect(within(list).getByRole('button', { name: 'can' })).toHaveAttribute('aria-pressed', 'false')
})
