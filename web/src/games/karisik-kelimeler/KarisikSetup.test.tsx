import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { fakeRealtime, renderWith } from '../../test/fakes'
import { KarisikSetup } from './KarisikSetup'
import { me, setupView } from './fixtures'

beforeEach(() => vi.stubGlobal('fetch', vi.fn(async () => Response.json({ token: 't', user: me }))))
afterEach(() => vi.unstubAllGlobals())

const chip = (name: string) => screen.getByRole('button', { name })

it('host picks one of six word counts', async () => {
  const rt = fakeRealtime()
  render(renderWith(<KarisikSetup view={setupView({ isHost: true })} connected={2} />, { rt }))

  for (const n of [10, 15, 20, 30, 40, 50]) expect(chip(`${n} kelime`)).toBeInTheDocument()
  expect(chip('10 kelime')).toHaveAttribute('aria-pressed', 'true')
  await userEvent.click(chip('40 kelime'))
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'settings', { words: 40 })
})

it('host starts the game', async () => {
  const rt = fakeRealtime()
  render(renderWith(<KarisikSetup view={setupView({ isHost: true })} connected={2} />, { rt }))
  await userEvent.click(chip('Oyunu başlat'))
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'begin', {})
})

it('start is disabled with fewer than two players', () => {
  render(renderWith(<KarisikSetup view={setupView({ isHost: true })} connected={1} />, { rt: fakeRealtime() }))
  expect(chip('Oyunu başlat')).toBeDisabled()
  expect(screen.getByText('En az 2 oyuncu gerekli')).toBeInTheDocument()
})

it('others see the choice read-only', () => {
  render(renderWith(<KarisikSetup view={setupView({ settings: { words: 30 } })} connected={3} />, { rt: fakeRealtime() }))
  expect(chip('30 kelime')).toHaveAttribute('aria-pressed', 'true')
  expect(chip('30 kelime')).toBeDisabled()
  expect(screen.queryByRole('button', { name: 'Oyunu başlat' })).not.toBeInTheDocument()
  expect(screen.getByText('Oda sahibi ayarlıyor, başlatınca oyun başlar.')).toBeInTheDocument()
})

it('explains the rules in one line', () => {
  render(renderWith(<KarisikSetup view={setupView()} connected={2} />, { rt: fakeRealtime() }))
  expect(
    screen.getByText('Karışık harflerden kelimeyi bul. İlk bilen, boş kutucuk kadar puan alır. 20 saniye kala ilk harf açılır.'),
  ).toBeInTheDocument()
})
