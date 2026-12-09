import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { fakeRealtime, renderWith } from '../../test/fakes'
import { me, setupView } from './fixtures'
import { MuhtemelSetup } from './MuhtemelSetup'

beforeEach(() => vi.stubGlobal('fetch', vi.fn(async () => Response.json({ token: 't', user: me }))))
afterEach(() => vi.unstubAllGlobals())

const chip = (name: string) => screen.getByRole('button', { name })

it('host picks question count and time; the full settings are sent', async () => {
  const rt = fakeRealtime()
  render(renderWith(<MuhtemelSetup view={setupView({ isHost: true })} connected={3} />, { rt }))

  expect(chip('10 soru')).toHaveAttribute('aria-pressed', 'true')
  await userEvent.click(chip('15 soru'))
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'settings', { questions: 15, seconds: 10 })
  await userEvent.click(chip('20 sn'))
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'settings', { questions: 10, seconds: 20 })
})

it('host starts the game', async () => {
  const rt = fakeRealtime()
  render(renderWith(<MuhtemelSetup view={setupView({ isHost: true })} connected={3} />, { rt }))
  await userEvent.click(chip('Oyunu başlat'))
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'begin', {})
})

it('start is disabled with fewer than three players', () => {
  render(renderWith(<MuhtemelSetup view={setupView({ isHost: true })} connected={2} />, { rt: fakeRealtime() }))
  expect(chip('Oyunu başlat')).toBeDisabled()
  expect(screen.getByText('En az 3 oyuncu gerekli')).toBeInTheDocument()
})

it('others see the choices read-only', () => {
  render(renderWith(<MuhtemelSetup view={setupView({ settings: { questions: 20, seconds: 15 } })} connected={4} />, { rt: fakeRealtime() }))
  expect(chip('20 soru')).toHaveAttribute('aria-pressed', 'true')
  expect(chip('20 soru')).toBeDisabled()
  expect(chip('15 sn')).toHaveAttribute('aria-pressed', 'true')
  expect(screen.queryByRole('button', { name: 'Oyunu başlat' })).not.toBeInTheDocument()
  expect(screen.getByText('Oda sahibi ayarlıyor, başlatınca oyun başlar.')).toBeInTheDocument()
})

it('explains the scoring in one line', () => {
  render(renderWith(<MuhtemelSetup view={setupView()} connected={3} />, { rt: fakeRealtime() }))
  expect(screen.getByText('En çok seçilen +2, onu tahmin eden +1. Kendine oy sayılmaz.')).toBeInTheDocument()
})
