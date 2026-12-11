import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { fakeRealtime, renderWith } from '../../test/fakes'
import { saveDraft } from './draft'
import { drawing, host, me, playingView, task, text } from './fixtures'
import { clearAssets } from './useAsset'
import { WriteStep } from './WriteStep'

beforeEach(() => {
  vi.stubGlobal('fetch', vi.fn(async () => Response.json({ token: 't', user: me })))
  vi.spyOn(HTMLCanvasElement.prototype, 'getContext').mockReturnValue(null)
  sessionStorage.clear()
  clearAssets()
})
afterEach(() => {
  vi.unstubAllGlobals()
  vi.restoreAllMocks()
})

it('writes the first sentence and sends it', async () => {
  const rt = fakeRealtime()
  render(renderWith(<WriteStep view={playingView()} />, { rt }))
  expect(screen.getByRole('heading', { name: 'Bir cümle yaz' })).toBeInTheDocument()
  const box = screen.getByRole('textbox', { name: 'Cümlen' })
  expect(screen.getByRole('button', { name: 'Bitti' })).toBeDisabled()
  await userEvent.type(box, 'a'.repeat(85))
  expect(box).toHaveValue('a'.repeat(80))
  expect(screen.getByText('80/80')).toBeInTheDocument()
  await userEvent.click(screen.getByRole('button', { name: 'Bitti' }))
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'submit', { step: 0, text: 'a'.repeat(80) })
})

it('asks for an idea and puts it in the box', async () => {
  const rt = fakeRealtime()
  const { rerender } = render(renderWith(<WriteStep view={playingView()} />, { rt }))
  await userEvent.click(screen.getByRole('button', { name: 'Fikir ver' }))
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'idea', { step: 0 })
  rerender(renderWith(<WriteStep view={playingView({ task: task({ idea: 'Kedi uzayda.' }) })} />, { rt }))
  expect(screen.getByRole('textbox', { name: 'Cümlen' })).toHaveValue('Kedi uzayda.')
})

it('describes a drawing', async () => {
  const invoke = vi.fn().mockResolvedValue({ ops: [] })
  const view = playingView({ step: 2, kind: 'describe', task: task({ kind: 'describe', prompt: drawing(host.id, 'd4'), promptSkipped: true }) })
  render(renderWith(<WriteStep view={view} />, { rt: fakeRealtime({ invoke }) }))
  expect(screen.getByRole('heading', { name: 'Bu çizim ne?' })).toBeInTheDocument()
  expect(await screen.findByRole('img', { name: 'Tahmin edilecek çizim' })).toBeInTheDocument()
  expect(screen.getByText('Önceki adım boş kaldı')).toBeInTheDocument()
  expect(screen.getByRole('textbox', { name: 'Tahminin' })).toBeInTheDocument()
  expect(screen.queryByRole('button', { name: 'Fikir ver' })).not.toBeInTheDocument()
})

it('rewrites a sentence when the drawing before was left empty', () => {
  const view = playingView({ step: 2, kind: 'describe', task: task({ kind: 'describe', prompt: text(host.id, 'Kedi uzayda.'), redo: true }) })
  render(renderWith(<WriteStep view={view} />, { rt: fakeRealtime() }))
  expect(screen.getByText('Bu cümleyi kendi sözlerinle yeniden yaz')).toBeInTheDocument()
  expect(screen.getByText('Kedi uzayda.')).toBeInTheDocument()
})

it('keeps what was typed across a reload', () => {
  saveDraft('abcd1234', 0, 'yarım kalan')
  render(renderWith(<WriteStep view={playingView()} />, { rt: fakeRealtime() }))
  expect(screen.getByRole('textbox', { name: 'Cümlen' })).toHaveValue('yarım kalan')
})

it('sends what is there when time runs out, once', async () => {
  saveDraft('abcd1234', 0, 'son an')
  const rt = fakeRealtime()
  const { rerender } = render(renderWith(<WriteStep view={playingView({ remainingMs: 0 })} />, { rt }))
  await vi.waitFor(() => expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'submit', { step: 0, text: 'son an' }))
  rerender(renderWith(<WriteStep view={playingView({ remainingMs: 0, done: [] })} />, { rt }))
  expect(rt.invoke).toHaveBeenCalledTimes(1)
})

it('with nothing written, nothing is sent when time runs out', async () => {
  const rt = fakeRealtime()
  render(renderWith(<WriteStep view={playingView({ remainingMs: 0 })} />, { rt }))
  await new Promise((r) => setTimeout(r, 20))
  expect(rt.invoke).not.toHaveBeenCalledWith('GameAction', 'submit', expect.anything())
})
