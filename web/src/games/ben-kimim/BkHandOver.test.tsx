import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { fakeRealtime, renderWith } from '../../test/fakes'
import { BkHandOver } from './BkHandOver'
import { ali, ayse, bkSeats, handOverView, me } from './fixtures'

beforeEach(() => vi.stubGlobal('fetch', vi.fn(async () => Response.json({ token: 't', user: me }))))
afterEach(() => vi.unstubAllGlobals())

it('reveals every head with how each player did', () => {
  render(renderWith(<BkHandOver view={handOverView()} />, { rt: fakeRealtime() }))
  const rows = within(screen.getByRole('list', { name: 'Bu el' }))
  const aliRow = within(rows.getByRole('listitem', { name: /^ali/ }))
  for (const t of ['Mehmet', 'ali', 'buldu', '2 soru', '+10']) expect(aliRow.getByText(t)).toBeInTheDocument()
  const ayseRow = within(rows.getByRole('listitem', { name: /^ayse/ }))
  for (const t of ['Zeynep', 'elendi', '2 soru', '+0']) expect(ayseRow.getByText(t)).toBeInTheDocument()
  const myRow = within(rows.getByRole('listitem', { name: /^mert/ }))
  expect(myRow.getByText('Elif')).toBeInTheDocument()
  expect(myRow.getByText('bulamadı')).toBeInTheDocument()
})

it('ranks by total; equal totals share a place', () => {
  const seats = bkSeats({ [me.id]: { avatar: 'b03', total: 9 }, [ayse.id]: { total: 9 }, [ali.id]: { total: 4 } })
  render(renderWith(<BkHandOver view={handOverView({ seats })} />, { rt: fakeRealtime() }))
  const ranks = within(screen.getByRole('list', { name: 'Sıralama' }))
  expect(ranks.getByRole('listitem', { name: '1. mert, 9 puan' })).toBeInTheDocument()
  expect(ranks.getByRole('listitem', { name: '1. ayse, 9 puan' })).toBeInTheDocument()
  expect(ranks.getByRole('listitem', { name: '3. ali, 4 puan' })).toBeInTheDocument()
})

it('the host deals the next hand; after the last one, the results', async () => {
  const rt = fakeRealtime()
  const { rerender } = render(renderWith(<BkHandOver view={handOverView()} />, { rt }))
  await userEvent.click(screen.getByRole('button', { name: 'Sonraki el' }))
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'next', { hand: 1 })
  rerender(renderWith(<BkHandOver view={handOverView({ hand: 5 })} />, { rt }))
  expect(screen.getByRole('button', { name: 'Sonuçları gör' })).toBeInTheDocument()
})

it('others wait for the host', () => {
  render(renderWith(<BkHandOver view={handOverView({ isHost: false })} />, { rt: fakeRealtime() }))
  expect(screen.queryByRole('button', { name: 'Sonraki el' })).not.toBeInTheDocument()
  expect(screen.getByText('Oda sahibi sonraki ele geçecek.')).toBeInTheDocument()
})
