import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { fakeRealtime, renderWith } from '../../test/fakes'
import { ayse, can, host, me, resultView } from './fixtures'
import { MuhtemelResult } from './MuhtemelResult'

beforeEach(() => vi.stubGlobal('fetch', vi.fn(async () => Response.json({ token: 't', user: me }))))
afterEach(() => vi.unstubAllGlobals())

const show = (view = resultView(), rt = fakeRealtime()) => {
  render(renderWith(<MuhtemelResult view={view} />, { rt }))
  return rt
}

it('names the most likely and shows the bars of votes from others', () => {
  show()
  expect(screen.getByRole('heading', { name: 'En muhtemel: ayse' })).toBeInTheDocument()
  expect(screen.getByText('Kim tatile gidip pasaportunu otelde unutur?')).toBeInTheDocument()
  expect(screen.getByLabelText('ayse: 2 oy')).toBeInTheDocument()
})

it('lists who voted for whom, with points; a vote for yourself and no vote are marked', () => {
  show()
  const list = within(screen.getByRole('list', { name: 'Kim kime' }))
  expect(list.getByRole('listitem', { name: 'veli → ayse, +1' })).toBeInTheDocument()
  expect(list.getByRole('listitem', { name: 'ali → ayse, +1' })).toBeInTheDocument()
  expect(list.getByRole('listitem', { name: 'ayse → kendine, +3' })).toBeInTheDocument()
  expect(list.getByRole('listitem', { name: 'can · oy vermedi, +0' })).toBeInTheDocument()
})

it('a tie names everyone; nobody picked says so', () => {
  const tie = resultView({
    result: { tally: [{ user: ayse.id, votes: 1 }, { user: can.id, votes: 1 }], top: [ayse.id, can.id], votes: [] },
  })
  const { unmount } = render(renderWith(<MuhtemelResult view={tie} />, { rt: fakeRealtime() }))
  expect(screen.getByRole('heading', { name: 'En muhtemel: ayse ve can' })).toBeInTheDocument()
  unmount()

  show(resultView({ result: { tally: [], top: [], votes: [] } }))
  expect(screen.getByRole('heading', { name: 'Kimse seçilmedi' })).toBeInTheDocument()
})

it('shows the standings', () => {
  show()
  const ranks = within(screen.getByRole('list', { name: 'Sıralama' })).getAllByRole('listitem')
  expect(ranks[0]).toHaveTextContent('ayse')
  expect(ranks[0]).toHaveTextContent('3')
})

it('equal totals share a place', () => {
  show()
  const ranks = within(screen.getByRole('list', { name: 'Sıralama' })).getAllByRole('listitem')
  expect(ranks.map((r) => r.getAttribute('aria-label'))).toEqual([
    '1. ayse, 3 puan',
    '2. veli, 1 puan',
    '2. ali, 1 puan',
    '4. can, 0 puan',
  ])
})

it('host moves to the next question; on the last one it says see results', async () => {
  const rt = show(resultView({ isHost: true, round: 3 }))
  await userEvent.click(screen.getByRole('button', { name: 'Sonraki soru' }))
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'next', { round: 3 })
})

it('the last question button says see results', () => {
  show(resultView({ isHost: true, round: 10 }))
  expect(screen.getByRole('button', { name: 'Sonuçları gör' })).toBeInTheDocument()
})

it('others wait for the host, no button', () => {
  show()
  expect(screen.queryByRole('button', { name: 'Sonraki soru' })).not.toBeInTheDocument()
  expect(screen.getByText('Oda sahibi sonraki soruya geçecek.')).toBeInTheDocument()
})

it('finished: the winner, the most likely of the game and back to lobby for the host', async () => {
  const rt = fakeRealtime()
  show(resultView({ stage: 'finished', isHost: true, winners: [ayse.id], mostLikely: [{ user: ayse.id, votes: 7 }] }), rt)
  expect(screen.getByRole('heading', { name: 'ayse kazandı!' })).toBeInTheDocument()
  expect(screen.getByText('Oyunun en muhtemeli: ayse (7 oy)')).toBeInTheDocument()
  await userEvent.click(screen.getByRole('button', { name: 'Lobiye dön' }))
  expect(rt.invoke).toHaveBeenCalledWith('EndGame')
})

it('finished: a tie for the win, and no most-likely line when nobody got a vote', () => {
  show(resultView({ stage: 'finished', winners: [host.id, ayse.id], mostLikely: [] }))
  expect(screen.getByRole('heading', { name: 'Berabere: veli ve ayse' })).toBeInTheDocument()
  expect(screen.queryByText(/Oyunun en muhtemeli/)).not.toBeInTheDocument()
})

it('a double tap on next sends it once', async () => {
  let release: (v: string) => void = () => {}
  const invoke = vi.fn(() => new Promise<string>((r) => (release = r)))
  const rt = fakeRealtime({ invoke: invoke as unknown as ReturnType<typeof fakeRealtime>['invoke'] })
  show(resultView({ isHost: true }), rt)
  const next = screen.getByRole('button', { name: 'Sonraki soru' })
  await userEvent.click(next)
  await userEvent.click(next)
  expect(invoke.mock.calls.filter((c) => (c as unknown[])[1] === 'next')).toHaveLength(1)
  release('ok')
})
