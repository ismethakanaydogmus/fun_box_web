import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { fakeRealtime, renderWith } from '../../test/fakes'
import { handOverView, me } from './fixtures'
import { SonKartHandOver } from './SonKartHandOver'

beforeEach(() => vi.stubGlobal('fetch', vi.fn(async () => Response.json({ token: 't', user: me }))))
afterEach(() => vi.unstubAllGlobals())

it('says who went out and for how much', () => {
  render(renderWith(<SonKartHandOver view={handOverView()} />, { rt: fakeRealtime() }))
  expect(screen.getByRole('heading', { name: 'ayse eli bitirdi, +42' })).toBeInTheDocument()
})

it('turns everyone’s cards over', () => {
  render(renderWith(<SonKartHandOver view={handOverView()} />, { rt: fakeRealtime() }))
  const row = screen.getByRole('listitem', { name: 'ali: 3 kart, 42 puan' })
  expect(within(row).getAllByRole('img').map((i) => i.getAttribute('aria-label'))).toEqual(['Kiremit 7', 'Hardal Atla', 'Renk'])
  expect(screen.queryByRole('listitem', { name: /^ayse:/ })).not.toBeInTheDocument()
})

it('ranks the totals, ties sharing a place', () => {
  render(renderWith(<SonKartHandOver view={handOverView()} />, { rt: fakeRealtime() }))
  const rows = within(screen.getByRole('list', { name: 'Sıralama' })).getAllByRole('listitem')
  expect(rows.map((r) => r.getAttribute('aria-label'))).toEqual(['1. ayse, 42 puan', '2. veli, 0 puan', '2. ali, 0 puan', '2. can, 0 puan'])
})

it('the host deals the next hand, once', async () => {
  const rt = fakeRealtime({ invoke: vi.fn(() => new Promise(() => {})) as never })
  render(renderWith(<SonKartHandOver view={handOverView({ isHost: true })} />, { rt }))
  await userEvent.dblClick(screen.getByRole('button', { name: 'Sonraki el' }))
  expect(rt.invoke).toHaveBeenCalledTimes(1)
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'next', { hand: 1 })
})

it('others wait for the host', () => {
  render(renderWith(<SonKartHandOver view={handOverView()} />, { rt: fakeRealtime() }))
  expect(screen.queryByRole('button', { name: 'Sonraki el' })).not.toBeInTheDocument()
  expect(screen.getByText('Oda sahibi sonraki eli başlatacak.')).toBeInTheDocument()
})

it('someone who left meanwhile is not listed nameless', () => {
  const v = handOverView()
  render(renderWith(<SonKartHandOver view={{ ...v, seats: v.seats.filter((s) => s.user.id !== me.id) }} />, { rt: fakeRealtime() }))
  expect(within(screen.getByRole('list', { name: 'Kalan kartlar' })).queryByRole('listitem', { name: /^: / })).not.toBeInTheDocument()
})
