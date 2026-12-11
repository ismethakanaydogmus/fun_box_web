import { render, screen } from '@testing-library/react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { fakeRealtime, renderWith } from '../../test/fakes'
import { DrawingView } from './DrawingView'
import { clearAssets } from './useAsset'

beforeEach(() => {
  vi.stubGlobal('fetch', vi.fn(async () => Response.json({ token: 't', user: { id: 'x' } })))
  vi.spyOn(HTMLCanvasElement.prototype, 'getContext').mockReturnValue(null)
  clearAssets()
})
afterEach(() => {
  vi.unstubAllGlobals()
  vi.restoreAllMocks()
})

it('fetches a drawing once and shows it', async () => {
  const invoke = vi.fn().mockResolvedValue({ ops: [{ t: 's', c: 0, w: 1, p: [1, 1, 9, 9] }] })
  render(
    renderWith(
      <>
        <DrawingView id="d7" label="Tahmin edilecek çizim" />
        <DrawingView id="d7" label="Aynı çizim" />
      </>,
      { rt: fakeRealtime({ invoke }) },
    ),
  )
  expect(await screen.findByRole('img', { name: 'Tahmin edilecek çizim' })).toBeInTheDocument()
  expect(await screen.findByRole('img', { name: 'Aynı çizim' })).toBeInTheDocument()
  expect(invoke).toHaveBeenCalledTimes(1)
  expect(invoke).toHaveBeenCalledWith('GameAsset', 'd7')
})

it('says so when the drawing cannot be had', async () => {
  const invoke = vi.fn().mockResolvedValue(null)
  render(renderWith(<DrawingView id="d8" label="Çizim" />, { rt: fakeRealtime({ invoke }) }))
  expect(await screen.findByText('Çizim yüklenemedi')).toBeInTheDocument()
})

it('asks for a canvas that is cheap to read back (fills read the pixels)', async () => {
  const getContext = vi.spyOn(HTMLCanvasElement.prototype, 'getContext')
  const invoke = vi.fn().mockResolvedValue({ ops: [] })
  render(renderWith(<DrawingView id="d9" label="Çizim" />, { rt: fakeRealtime({ invoke }) }))
  await screen.findByRole('img', { name: 'Çizim' })
  await vi.waitFor(() => expect(getContext).toHaveBeenCalledWith('2d', { willReadFrequently: true }))
})
