import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { fakeRealtime, renderWith, user } from '../../test/fakes'
import { BkSetup } from './BkSetup'
import { me, setupView } from './fixtures'

beforeEach(() => vi.stubGlobal('fetch', vi.fn(async () => Response.json({ token: 't', user: me }))))
afterEach(() => vi.unstubAllGlobals())

const btn = (name: string) => screen.getByRole('button', { name })

it('host picks how many hands', async () => {
  const rt = fakeRealtime()
  render(renderWith(<BkSetup view={setupView()} />, { rt }))
  for (const n of [3, 5, 7, 9, 11, 13]) expect(btn(`${n} el`)).toBeInTheDocument()
  expect(btn('5 el')).toHaveAttribute('aria-pressed', 'true')
  await userEvent.click(btn('9 el'))
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'settings', { hands: 9, chat: true })
})

it('host turns the chat off', async () => {
  const rt = fakeRealtime()
  render(renderWith(<BkSetup view={setupView()} />, { rt }))
  expect(btn('Sohbet')).toHaveAttribute('aria-pressed', 'true')
  await userEvent.click(btn('Sohbet'))
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'settings', { hands: 5, chat: false })
})

it('host starts; not alone', async () => {
  const rt = fakeRealtime()
  const { rerender } = render(renderWith(<BkSetup view={setupView()} />, { rt }))
  await userEvent.click(btn('Oyunu başlat'))
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'begin', {})
  rerender(renderWith(<BkSetup view={setupView({ candidates: [me], seated: [me.id] })} />, { rt }))
  expect(btn('Oyunu başlat')).toBeDisabled()
  expect(screen.getByText('En az 2 kişi gerekli.')).toBeInTheDocument()
})

it('with more than eight people the host chooses who plays', async () => {
  const rt = fakeRealtime()
  const many = Array.from({ length: 10 }, (_, i) => user(`kisi${i}`, 100 + i))
  render(renderWith(<BkSetup view={setupView({ candidates: many, seated: many.slice(0, 8).map((u) => u.id) })} />, { rt }))
  const list = screen.getByRole('list', { name: 'Oyuncular' })
  expect(within(list).getByRole('button', { name: 'kisi0' })).toHaveAttribute('aria-pressed', 'true')
  expect(within(list).getByRole('button', { name: 'kisi9' })).toHaveAttribute('aria-pressed', 'false')
  expect(screen.getByText('8/8 oynuyor')).toBeInTheDocument()
  await userEvent.click(within(list).getByRole('button', { name: 'kisi0' }))
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'seat', { user: many[0].id, seated: false })
})

it('no player list when everyone plays', () => {
  render(renderWith(<BkSetup view={setupView()} />, { rt: fakeRealtime() }))
  expect(screen.queryByRole('list', { name: 'Oyuncular' })).not.toBeInTheDocument()
})

it('others watch the choices', () => {
  render(renderWith(<BkSetup view={setupView({ isHost: false, settings: { hands: 7, chat: false } })} />, { rt: fakeRealtime() }))
  expect(btn('7 el')).toHaveAttribute('aria-pressed', 'true')
  expect(btn('7 el')).toBeDisabled()
  expect(btn('Sohbet')).toHaveAttribute('aria-pressed', 'false')
  expect(screen.queryByRole('button', { name: 'Oyunu başlat' })).not.toBeInTheDocument()
  expect(screen.getByText('Oyunu oda sahibi başlatacak.')).toBeInTheDocument()
})

it('explains the game in one line', () => {
  render(renderWith(<BkSetup view={setupView()} />, { rt: fakeRealtime() }))
  expect(
    screen.getByText(
      'Sıran gelince kafandaki kişiyle ilgili ortamdakilere sesli bir evet/hayır sorusu sor. Cevaba göre tahtandan kişileri indir. Emin olunca tahmin et; yanlışsa bu elden elenirsin.',
    ),
  ).toBeInTheDocument()
})
