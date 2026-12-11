import { fireEvent, render, screen, within } from '@testing-library/react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { fakeRealtime, renderWith } from '../../test/fakes'
import { DrawStep } from './DrawStep'
import { drawing, host, me, playingView, task, text } from './fixtures'

const ctx = new Proxy({}, { get: () => () => ({ data: new Uint8ClampedArray(4) }) })

beforeEach(() => {
  vi.stubGlobal('fetch', vi.fn(async () => Response.json({ token: 't', user: me })))
  vi.spyOn(HTMLCanvasElement.prototype, 'getContext').mockReturnValue(ctx as unknown as CanvasRenderingContext2D)
  vi.spyOn(HTMLCanvasElement.prototype, 'getBoundingClientRect').mockReturnValue({ left: 0, top: 0, width: 800, height: 800 } as DOMRect)
  sessionStorage.clear()
})
afterEach(() => {
  vi.unstubAllGlobals()
  vi.restoreAllMocks()
})

const view = (remainingMs: number) => playingView({ step: 1, kind: 'draw', remainingMs, task: task({ kind: 'draw', prompt: text(host.id, 'Kedi uzayda.') }) })

it('sends the line still being drawn when time runs out', async () => {
  const rt = fakeRealtime()
  const { rerender } = render(renderWith(<DrawStep view={view(5000)} />, { rt }))
  const pad = screen.getByRole('img', { name: 'Çizim alanı' })
  const at = (x: number, y: number) => ({ pointerId: 1, pointerType: 'touch', button: 0, clientX: x, clientY: y })
  fireEvent.pointerDown(pad, at(10, 10))
  fireEvent.pointerMove(pad, at(300, 300))
  rerender(renderWith(<DrawStep view={view(0)} />, { rt }))
  await vi.waitFor(() =>
    expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'submit', { step: 1, drawing: { ops: [{ t: 's', c: 0, w: 1, p: [10, 10, 300, 300] }] } }),
  )
})

it('the drawing to draw again can be opened large', async () => {
  const invoke = vi.fn().mockResolvedValue({ ops: [] })
  const v = playingView({ step: 3, kind: 'draw', task: task({ kind: 'draw', redo: true, prompt: drawing(host.id, 'd5') }) })
  render(renderWith(<DrawStep view={v} />, { rt: fakeRealtime({ invoke }) }))
  fireEvent.click(await screen.findByRole('button', { name: 'Çizimi büyüt' }))
  const dialog = screen.getByRole('dialog', { name: 'Yeniden çizilecek çizim' })
  expect(within(dialog).getByRole('img', { name: 'Yeniden çizilecek çizim' })).toBeInTheDocument()
})
