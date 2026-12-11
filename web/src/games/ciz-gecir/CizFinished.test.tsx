import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { fakeRealtime, renderWith } from '../../test/fakes'
import { CizFinished } from './CizFinished'
import { finishedView, me } from './fixtures'
import { clearAssets } from './useAsset'

beforeEach(() => {
  vi.stubGlobal('fetch', vi.fn(async () => Response.json({ token: 't', user: me })))
  vi.spyOn(HTMLCanvasElement.prototype, 'getContext').mockReturnValue(null)
  clearAssets()
})
afterEach(() => {
  vi.unstubAllGlobals()
  vi.restoreAllMocks()
})

it('browses every album and can save a drawing', async () => {
  const invoke = vi.fn().mockResolvedValue({ ops: [] })
  render(renderWith(<CizFinished view={finishedView()} />, { rt: fakeRealtime({ invoke }) }))
  expect(screen.getByRole('heading', { name: "ayse'nin albümü" })).toBeInTheDocument()
  expect(screen.getByText('Penguen sörf yapıyor.')).toBeInTheDocument()
  expect(await screen.findByRole('button', { name: 'Resmi kaydet' })).toBeEnabled()
  await userEvent.click(screen.getByRole('button', { name: 'veli' }))
  expect(screen.getByRole('button', { name: 'veli' })).toHaveAttribute('aria-pressed', 'true')
  expect(screen.getByText('Kedi uzayda.')).toBeInTheDocument()
  await userEvent.click(screen.getByRole('button', { name: 'ali' }))
  expect(screen.getByText('(öneri)')).toBeInTheDocument()
  expect(screen.getByText('Boş kaldı')).toBeInTheDocument()
})

it('the host goes back to the lobby; others wait', async () => {
  const rt = fakeRealtime()
  const { rerender } = render(renderWith(<CizFinished view={finishedView({ isHost: true })} />, { rt }))
  await userEvent.click(screen.getByRole('button', { name: 'Lobiye dön' }))
  expect(rt.invoke).toHaveBeenCalledWith('EndGame')
  rerender(renderWith(<CizFinished view={finishedView()} />, { rt }))
  expect(screen.getByText('Oda sahibi lobiye dönünce yeni oyun seçilir.')).toBeInTheDocument()
})

it('starts at the top, and goes back there for each album', async () => {
  // Newer browsers return a promise from scrollTo; an effect must not hand that back to React.
  const scroll = vi.fn(() => Promise.resolve())
  window.scrollTo = scroll as unknown as typeof window.scrollTo
  render(renderWith(<CizFinished view={finishedView()} />, { rt: fakeRealtime() }))
  expect(scroll).toHaveBeenCalledTimes(1)
  await userEvent.click(screen.getByRole('button', { name: 'veli' }))
  expect(scroll).toHaveBeenCalledTimes(2)
})
