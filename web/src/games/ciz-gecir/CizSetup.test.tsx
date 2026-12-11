import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { fakeRealtime, renderWith } from '../../test/fakes'
import { CizSetup } from './CizSetup'
import { ayse, host, me, setupView } from './fixtures'

beforeEach(() => vi.stubGlobal('fetch', vi.fn(async () => Response.json({ token: 't', user: me }))))
afterEach(() => vi.unstubAllGlobals())

it('the host picks the pace and the length', async () => {
  const rt = fakeRealtime()
  render(renderWith(<CizSetup view={setupView({ isHost: true })} />, { rt }))
  expect(screen.getByRole('button', { name: 'Normal' })).toHaveAttribute('aria-pressed', 'true')
  expect(screen.getByText('Yazma 40 sn, çizim 90 sn, tahmin 40 sn')).toBeInTheDocument()
  await userEvent.click(screen.getByRole('button', { name: 'Yavaş' }))
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'settings', { pace: 'yavas', length: 'tam' })
  await userEvent.click(screen.getByRole('button', { name: 'Kısa' }))
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'settings', { pace: 'normal', length: 'kisa' })
  await userEvent.click(screen.getByRole('button', { name: 'Başlat' }))
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'begin', {})
  expect(screen.getByText('3 kişi oynayacak')).toBeInTheDocument()
})

it('needs three people', () => {
  render(renderWith(<CizSetup view={setupView({ isHost: true, candidates: [host, ayse] })} />, { rt: fakeRealtime() }))
  expect(screen.getByRole('button', { name: 'Başlat' })).toBeDisabled()
  expect(screen.getByText('En az 3 kişi gerekli')).toBeInTheDocument()
})

it('others wait, and cannot change anything', () => {
  render(renderWith(<CizSetup view={setupView({ settings: { pace: 'suresiz', length: 'tam' } })} />, { rt: fakeRealtime() }))
  expect(screen.getByText('Oda sahibi ayarları seçiyor.')).toBeInTheDocument()
  expect(screen.getByRole('button', { name: 'Süresiz' })).toBeDisabled()
  expect(screen.getByText('Herkes bitirince geçilir; oda sahibi turu bitirebilir.')).toBeInTheDocument()
  expect(screen.queryByRole('button', { name: 'Başlat' })).not.toBeInTheDocument()
})
