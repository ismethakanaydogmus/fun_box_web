import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { fakeRealtime, renderWith } from '../../test/fakes'
import { ayse, can, me, tableView, waitingView } from './fixtures'
import { SonKartTable } from './SonKartTable'
import type { SonKartView } from './types'

beforeEach(() => vi.stubGlobal('fetch', vi.fn(async () => Response.json({ token: 't', user: me }))))
afterEach(() => vi.unstubAllGlobals())

async function show(view: SonKartView = tableView(), rt = fakeRealtime()) {
  const r = render(renderWith(<SonKartTable view={view} />, { rt }))
  await screen.findByText(view.isPlayer ? /^Sıra (sende|\S+'[dt][ae])$/ : 'İzliyorsun')
  return { rt, ...r }
}

const hand = () => within(screen.getByRole('list', { name: 'Elim' }))
const btn = (name: string) => screen.getByRole('button', { name })

it('labels every seat with its card count', async () => {
  await show()
  for (const name of ['veli, 7 kart', 'ali, 5 kart', 'ayse, son kart', 'can, 7 kart'])
    expect(screen.getByRole('listitem', { name })).toBeInTheDocument()
})

it('shows the top card, the color and whose turn with the clock', async () => {
  await show()
  expect(within(screen.getByRole('region', { name: 'Ortadaki kart' })).getByRole('img', { name: 'Çuha 5' })).toBeInTheDocument()
  expect(screen.getByText('Renk: Çuha')).toBeInTheDocument()
  expect(screen.getByText('Sıra sende')).toBeInTheDocument()
  expect(screen.getByRole('timer', { name: 'Kalan süre' })).toHaveTextContent('45')
})

it('lists my cards in the order the server sorted them', async () => {
  await show()
  expect(hand().getAllByRole('button').map((b) => b.getAttribute('aria-label'))).toEqual([
    'Çuha 3',
    'Çuha Atla',
    'Hardal 5',
    'Mürdüm 9',
    'Renk',
  ])
  expect(hand().getByRole('button', { name: 'Mürdüm 9' })).toHaveAttribute('aria-disabled', 'true')
})

it('first tap picks a card, the second plays it', async () => {
  const { rt } = await show()
  const c3 = hand().getByRole('button', { name: 'Çuha 3' })
  await userEvent.click(c3)
  expect(c3).toHaveAttribute('aria-pressed', 'true')
  expect(rt.invoke).not.toHaveBeenCalled()
  await userEvent.click(c3)
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'play', { hand: 1, turn: 6, card: 1 })
})

it('a wild asks for a color before it is played', async () => {
  const { rt } = await show()
  const wild = hand().getByRole('button', { name: 'Renk' })
  await userEvent.click(wild)
  await userEvent.click(wild)
  expect(rt.invoke).not.toHaveBeenCalled()
  const picker = screen.getByRole('group', { name: 'Renk seç' })
  await userEvent.click(within(picker).getByRole('button', { name: 'Mürdüm' }))
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'play', { hand: 1, turn: 6, card: 5, color: 'murdum' })
})

it('draws, then can pass', async () => {
  const rt = fakeRealtime()
  const { rerender } = await show(tableView(), rt)
  await userEvent.click(btn('Kart çek'))
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'draw', { hand: 1, turn: 6 })
  rerender(renderWith(<SonKartTable view={tableView({ drawn: 9, playable: [] })} />, { rt }))
  expect(screen.queryByRole('button', { name: 'Kart çek' })).not.toBeInTheDocument()
  await userEvent.click(btn('Pas'))
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'pass', { hand: 1, turn: 6 })
})

it('on someone else’s turn says whose and keeps my cards in hand', async () => {
  const { rt } = await show(waitingView())
  expect(screen.getByText("Sıra ayse'de")).toBeInTheDocument()
  for (const b of hand().getAllByRole('button')) expect(b).toHaveAttribute('aria-disabled', 'true')
  expect(screen.queryByRole('button', { name: 'Kart çek' })).not.toBeInTheDocument()
  await userEvent.click(hand().getByRole('button', { name: 'Çuha 3' }))
  expect(rt.invoke).not.toHaveBeenCalled()
})

it('names follow Turkish vowel harmony', async () => {
  await show(waitingView({ turnUser: can.id }))
  expect(screen.getByText("Sıra can'da")).toBeInTheDocument()
})

it('a spectator sees the table but no hand', async () => {
  await show(tableView({ isPlayer: false, hand: [], playable: [], turnUser: can.id }))
  expect(screen.queryByRole('list', { name: 'Elim' })).not.toBeInTheDocument()
  expect(screen.getByText('İzliyorsun')).toBeInTheDocument()
  expect(screen.getByRole('listitem', { name: 'ayse, son kart' })).toBeInTheDocument()
})

it('buzzes once when my turn comes', async () => {
  const vibrate = vi.fn()
  Object.defineProperty(navigator, 'vibrate', { value: vibrate, configurable: true })
  const rt = fakeRealtime()
  const { rerender } = await show(waitingView(), rt)
  expect(vibrate).not.toHaveBeenCalled()
  rerender(renderWith(<SonKartTable view={tableView({ turn: 7 })} />, { rt }))
  expect(vibrate).toHaveBeenCalledWith(40)
  rerender(renderWith(<SonKartTable view={tableView({ turn: 7, remainingMs: 30_000 })} />, { rt }))
  expect(vibrate).toHaveBeenCalledTimes(1)
  delete (navigator as { vibrate?: unknown }).vibrate
})

it('with a penalty on me: says so, shows the badge, and pays it', async () => {
  const { rt } = await show(tableView({ penalty: 4, playable: [5] }))
  expect(screen.getByText('+4 çekiyorsun ya da aktar')).toBeInTheDocument()
  expect(screen.getByRole('img', { name: 'Birikmiş ceza +4' })).toBeInTheDocument()
  expect(screen.queryByRole('button', { name: 'Kart çek' })).not.toBeInTheDocument()
  await userEvent.click(btn('+4 çek'))
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'draw', { hand: 1, turn: 6 })
})

it('a penalty I cannot pass on is just drawn', async () => {
  await show(tableView({ penalty: 2, playable: [] }))
  expect(screen.getByText('+2 çekiyorsun')).toBeInTheDocument()
})

it('with two cards on my turn I can call last card', async () => {
  const { rt } = await show(tableView({ hand: tableView().hand.slice(0, 2), playable: [1, 2] }))
  await userEvent.click(btn('Son kart!'))
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'call', { hand: 1 })
})

it('no call button once called, or with more cards', async () => {
  const rt = fakeRealtime()
  const { rerender } = await show(tableView(), rt)
  expect(screen.queryByRole('button', { name: 'Son kart!' })).not.toBeInTheDocument()
  const two = tableView().hand.slice(0, 2)
  rerender(
    renderWith(
      <SonKartTable view={tableView({ hand: two, lastMove: { seq: 9, user: me.id, kind: 'call', card: null, count: 0 } })} />,
      { rt },
    ),
  )
  expect(screen.queryByRole('button', { name: 'Son kart!' })).not.toBeInTheDocument()
})

it('no call button with two cards when neither can be played', async () => {
  await show(tableView({ hand: tableView().hand.slice(0, 2), playable: [] }))
  expect(screen.queryByRole('button', { name: 'Son kart!' })).not.toBeInTheDocument()
})

it('someone forgot: I can catch them', async () => {
  const { rt } = await show(waitingView({ catchable: ayse.id }))
  await userEvent.click(btn('Yakala!'))
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'catch', { hand: 1, target: ayse.id })
})

it('I forgot: I can still call it', async () => {
  const { rt } = await show(waitingView({ catchable: me.id, hand: tableView().hand.slice(0, 1) }))
  expect(screen.queryByRole('button', { name: 'Yakala!' })).not.toBeInTheDocument()
  await userEvent.click(btn('Son kart!'))
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'call', { hand: 1 })
})

it('a spectator cannot catch', async () => {
  await show(tableView({ isPlayer: false, hand: [], playable: [], turnUser: can.id, catchable: ayse.id }))
  expect(screen.queryByRole('button', { name: 'Yakala!' })).not.toBeInTheDocument()
})

it('keeps my hand in place between turns, only the pick is dropped', async () => {
  const rt = fakeRealtime()
  const { rerender } = await show(tableView(), rt)
  const strip = screen.getByRole('list', { name: 'Elim' }).parentElement
  await userEvent.click(hand().getByRole('button', { name: 'Çuha 3' }))
  rerender(renderWith(<SonKartTable view={tableView({ turn: 7 })} />, { rt }))
  expect(screen.getByRole('list', { name: 'Elim' }).parentElement).toBe(strip)
  expect(hand().getByRole('button', { name: 'Çuha 3' })).toHaveAttribute('aria-pressed', 'false')
})

it('names who threw the penalty', async () => {
  const thrown = { seq: 3, user: ayse.id, kind: 'play' as const, card: { id: 77, color: null, kind: 'arti4' as const, number: 0 }, count: 0 }
  await show(tableView({ penalty: 6, playable: [5], lastMove: thrown }))
  expect(screen.getByText('ayse +4 attı, 6 kart çekiyorsun ya da aktar')).toBeInTheDocument()
})

it('off-turn cards stay reachable by keyboard', async () => {
  await show(waitingView())
  for (const b of hand().getAllByRole('button')) expect(b).not.toBeDisabled()
})

it('the draw pile says it draws', async () => {
  const { rt } = await show()
  await userEvent.click(btn('Kart çek, destede 70 kart'))
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'draw', { hand: 1, turn: 6 })
})

it('a disconnected seat says so', async () => {
  await show(tableView({ seats: tableView().seats.map((s) => (s.user.id === can.id ? { ...s, connected: false } : s)) }))
  expect(screen.getByRole('listitem', { name: 'can, 7 kart, bağlantı yok' })).toBeInTheDocument()
})

it('a quick double tap sends one draw and one play', async () => {
  const rt = fakeRealtime({ invoke: vi.fn(() => new Promise(() => {})) as never })
  await show(tableView(), rt)
  await userEvent.dblClick(btn('Kart çek'))
  expect(rt.invoke).toHaveBeenCalledTimes(1)
})

it('a third tap on a played card sends nothing more', async () => {
  const rt = fakeRealtime({ invoke: vi.fn(() => new Promise(() => {})) as never })
  await show(tableView(), rt)
  const c3 = hand().getByRole('button', { name: 'Çuha 3' })
  await userEvent.click(c3)
  await userEvent.click(c3)
  await userEvent.click(c3)
  expect(rt.invoke).toHaveBeenCalledTimes(1)
})
