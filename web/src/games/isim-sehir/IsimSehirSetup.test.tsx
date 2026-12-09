import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { fakeRealtime, renderWith } from '../../test/fakes'
import { me, setupView } from './fixtures'
import { IsimSehirSetup } from './IsimSehirSetup'

beforeEach(() => vi.stubGlobal('fetch', vi.fn(async () => Response.json({ token: 't', user: me }))))
afterEach(() => vi.unstubAllGlobals())

const chip = (name: string) => screen.getByRole('button', { name })

it('host toggles a category and the full settings are sent', async () => {
  const rt = fakeRealtime()
  render(renderWith(<IsimSehirSetup view={setupView({ isHost: true })} />, { rt }))

  expect(chip('İsim')).toHaveAttribute('aria-pressed', 'true')
  expect(chip('Marka')).toHaveAttribute('aria-pressed', 'false')
  await userEvent.click(chip('Marka'))

  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'settings', {
    categories: ['isim', 'sehir', 'ulke', 'hayvan', 'bitki', 'esya', 'marka'],
    rounds: 5,
    seconds: 90,
    hardLetters: [],
  })
})

it('a category cannot go below three', () => {
  const view = setupView({ isHost: true, settings: { categories: ['isim', 'sehir', 'ulke'], rounds: 5, seconds: 90, hardLetters: [] } })
  render(renderWith(<IsimSehirSetup view={view} />, { rt: fakeRealtime() }))

  expect(chip('İsim')).toBeDisabled()
  expect(chip('Marka')).toBeEnabled()
})

it('host picks rounds, time and hard letters, then starts', async () => {
  const rt = fakeRealtime()
  render(renderWith(<IsimSehirSetup view={setupView({ isHost: true })} />, { rt }))

  await userEvent.click(chip('10 tur'))
  await userEvent.click(chip('120 sn'))
  await userEvent.click(chip('J'))
  await userEvent.click(screen.getByRole('button', { name: 'Oyunu başlat' }))

  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'settings', expect.objectContaining({ rounds: 10 }))
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'settings', expect.objectContaining({ seconds: 120 }))
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'settings', expect.objectContaining({ hardLetters: ['J'] }))
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'begin', {})
})

it('others see the settings read-only', () => {
  render(renderWith(<IsimSehirSetup view={setupView()} />, { rt: fakeRealtime() }))

  expect(chip('İsim')).toBeDisabled()
  expect(chip('5 tur')).toBeDisabled()
  expect(screen.queryByRole('button', { name: 'Oyunu başlat' })).not.toBeInTheDocument()
  expect(screen.getByText('Oda sahibi ayarlıyor, başlatınca oyun başlar.')).toBeInTheDocument()
})
