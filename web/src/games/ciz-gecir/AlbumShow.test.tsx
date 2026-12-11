import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { fakeRealtime, renderWith } from '../../test/fakes'
import { AlbumShow } from './AlbumShow'
import { albumView, ayse, drawing, host, me, text } from './fixtures'
import { clearAssets } from './useAsset'

beforeEach(() => {
  vi.stubGlobal('fetch', vi.fn(async () => Response.json({ token: 't', user: me })))
  vi.spyOn(HTMLCanvasElement.prototype, 'getContext').mockReturnValue(null)
  Element.prototype.scrollIntoView = vi.fn()
  clearAssets()
})
afterEach(() => {
  vi.unstubAllGlobals()
  vi.restoreAllMocks()
})

const entries = [text(ayse.id, 'Penguen sörf yapıyor.', { suggested: true }), drawing(host.id, 'd1'), text(me.id, '', { empty: true, text: null })]

it('names whose album it is and who made each step', () => {
  render(renderWith(<AlbumShow view={albumView()} />, { rt: fakeRealtime() }))
  expect(screen.getByRole('heading', { name: "ayse'nin albümü (1/3)" })).toBeInTheDocument()
  expect(screen.getByText('Penguen sörf yapıyor.')).toBeInTheDocument()
  expect(screen.getByText('Oda sahibi albümü açıyor.')).toBeInTheDocument()
})

it('shows suggestions and empty steps for what they are', async () => {
  const view = albumView({ show: { album: 0, albums: 3, owner: ayse.id, revealed: 3, total: 3, entries } })
  render(renderWith(<AlbumShow view={view} />, { rt: fakeRealtime({ invoke: vi.fn().mockResolvedValue({ ops: [] }) }) }))
  expect(screen.getByText('(öneri)')).toBeInTheDocument()
  expect(screen.getByText('Boş kaldı')).toBeInTheDocument()
  expect(await screen.findByRole('img', { name: 'veli çizdi' })).toBeInTheDocument()
})

it('the host reveals the next step, then the next album, then ends the show', async () => {
  const rt = fakeRealtime()
  const { rerender } = render(renderWith(<AlbumShow view={albumView({ isHost: true })} />, { rt }))
  await userEvent.click(screen.getByRole('button', { name: 'Sonraki' }))
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'next', { album: 0, revealed: 1 })

  rerender(renderWith(<AlbumShow view={albumView({ isHost: true, show: { album: 0, albums: 3, owner: ayse.id, revealed: 3, total: 3, entries } })} />, { rt }))
  expect(screen.getByRole('button', { name: 'Sonraki albüm' })).toBeInTheDocument()

  rerender(renderWith(<AlbumShow view={albumView({ isHost: true, show: { album: 2, albums: 3, owner: me.id, revealed: 3, total: 3, entries } })} />, { rt }))
  expect(screen.getByRole('heading', { name: "ali'nin albümü (3/3)" })).toBeInTheDocument()
  await userEvent.click(screen.getByRole('button', { name: 'Gösterimi bitir' }))
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'next', { album: 2, revealed: 3 })
})
