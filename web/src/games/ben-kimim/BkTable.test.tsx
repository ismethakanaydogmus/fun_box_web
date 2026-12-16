import { render, screen, within } from '@testing-library/react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { fakeRealtime, renderWith } from '../../test/fakes'
import { BkTable } from './BkTable'
import { ali, ayse, bkSeats, me, myTurnView, playingView } from './fixtures'
import type { BkView } from './types'

beforeEach(() => vi.stubGlobal('fetch', vi.fn(async () => Response.json({ token: 't', user: me }))))
afterEach(() => vi.unstubAllGlobals())

async function show(view: BkView = playingView(), rt = fakeRealtime()) {
  const r = render(renderWith(<BkTable view={view} />, { rt }))
  await screen.findByRole('list', { name: 'Kafalar' })
  await screen.findByRole('button', { name: 'Zeynep' })
  return { rt, ...r }
}

it('my place on the heads strip is a question mark; my own face is nowhere', async () => {
  const { container } = await show()
  const heads = within(screen.getByRole('list', { name: 'Kafalar' }))
  expect(heads.getByRole('img', { name: 'Sen' })).toHaveTextContent('?')
  expect(heads.getByText('ayse')).toBeInTheDocument()
  expect(heads.getByText('ali')).toBeInTheDocument()
  // Heads show only the others' people: Zeynep (ayse) and Mehmet (ali).
  const srcs = [...container.querySelectorAll('[aria-label="Kafalar"] img')].map((i) => i.getAttribute('src'))
  expect(srcs).toHaveLength(2)
})

it("someone else's turn: answer their question", async () => {
  await show()
  expect(screen.getByText("Sıra ayse'de. Sorusunu cevaplayın.")).toBeInTheDocument()
})

it('buzzes once when my turn comes', async () => {
  const vibrate = vi.fn()
  Object.defineProperty(navigator, 'vibrate', { value: vibrate, configurable: true })
  const rt = fakeRealtime()
  const { rerender } = await show(playingView(), rt)
  expect(vibrate).not.toHaveBeenCalled()
  rerender(renderWith(<BkTable view={myTurnView()} />, { rt }))
  expect(vibrate).toHaveBeenCalledTimes(1)
  rerender(renderWith(<BkTable view={myTurnView({ remainingMs: 90_000 })} />, { rt }))
  expect(vibrate).toHaveBeenCalledTimes(1)
  delete (navigator as { vibrate?: unknown }).vibrate
})

it('found and out', async () => {
  const rt = fakeRealtime()
  const { rerender } = await show(playingView({ seats: bkSeats({ [me.id]: { avatar: 'b03', status: 'found', handPoints: 11 } }) }), rt)
  expect(screen.getByText('Buldun! +11')).toBeInTheDocument()
  rerender(renderWith(<BkTable view={playingView({ seats: bkSeats({ [me.id]: { avatar: 'b03', status: 'out' } }) })} />, { rt }))
  expect(screen.getByText('Elendin. Diğerlerinin sorularını cevaplamaya devam et.')).toBeInTheDocument()
})

it('marks how the others did', async () => {
  await show(playingView({ seats: bkSeats({ [ayse.id]: { status: 'found' }, [ali.id]: { status: 'out' } }) }))
  const heads = within(screen.getByRole('list', { name: 'Kafalar' }))
  expect(heads.getByRole('listitem', { name: 'ayse, buldu' })).toBeInTheDocument()
  expect(heads.getByRole('listitem', { name: 'ali, elendi' })).toBeInTheDocument()
})

it('a hidden tab shows my turn in its title', async () => {
  Object.defineProperty(document, 'hidden', { value: true, configurable: true })
  document.title = 'Fun Box'
  const rt = fakeRealtime()
  const { rerender } = await show(playingView(), rt)
  expect(document.title).toBe('Fun Box')
  rerender(renderWith(<BkTable view={myTurnView()} />, { rt }))
  expect(document.title).toBe('Sıra sende!')
  rerender(renderWith(<BkTable view={playingView({ turn: 3 })} />, { rt }))
  expect(document.title).toBe('Fun Box')
  delete (document as { hidden?: unknown }).hidden
})

it("names the person on each other player's head", async () => {
  await show()
  const heads = within(screen.getByRole('list', { name: 'Kafalar' }))
  expect(within(heads.getByRole('listitem', { name: 'ayse' })).getByText('Zeynep')).toBeInTheDocument()
  expect(within(heads.getByRole('listitem', { name: 'ali' })).getByText('Mehmet')).toBeInTheDocument()
})

it('the chat button sits in the heads row, not over the board', async () => {
  render(renderWith(<BkTable view={playingView()} chat={<button type="button">Sohbet</button>} />, { rt: fakeRealtime() }))
  const row = (await screen.findByRole('list', { name: 'Kafalar' })).parentElement!
  expect(within(row).getByRole('button', { name: 'Sohbet' })).toBeInTheDocument()
})

it('back in the room mid-hand: told to wait for the next hand', async () => {
  await show(playingView({ seats: bkSeats({ [me.id]: { avatar: 'b03', status: 'left' } }) }))
  expect(screen.getByText('Bu elden çıktın. Sonraki elde yine oynarsın.')).toBeInTheDocument()
})

it('takes exactly the rest of the screen, so the stand fits without scrolling', async () => {
  await show()
  const table = screen.getByRole('list', { name: 'Kafalar' }).closest('[data-table]') as HTMLElement
  // A small margin keeps the bottom bar off the screen's edge.
  expect(table.style.height).toBe(`${window.innerHeight - 12}px`)
})
