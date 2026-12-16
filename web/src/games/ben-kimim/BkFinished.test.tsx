import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { fakeRealtime, renderWith } from '../../test/fakes'
import { BkFinished } from './BkFinished'
import { ali, ayse, bkSeats, finishedView, me } from './fixtures'

beforeEach(() => vi.stubGlobal('fetch', vi.fn(async () => Response.json({ token: 't', user: me }))))
afterEach(() => vi.unstubAllGlobals())

it('names the winner and ranks everyone', async () => {
  const rt = fakeRealtime()
  render(renderWith(<BkFinished view={finishedView()} />, { rt }))
  expect(screen.getByRole('heading', { name: 'ali kazandı!' })).toBeInTheDocument()
  const ranks = within(screen.getByRole('list', { name: 'Sıralama' }))
  expect(ranks.getAllByRole('listitem').map((li) => li.getAttribute('aria-label'))).toEqual(['1. ali, 18 puan', '2. mert, 9 puan', '3. ayse, 4 puan'])
  await userEvent.click(screen.getByRole('button', { name: 'Lobiye dön' }))
  expect(rt.invoke).toHaveBeenCalledWith('EndGame')
})

it('a tie names everyone on top', () => {
  const seats = bkSeats({ [me.id]: { avatar: 'b03', total: 12 }, [ayse.id]: { total: 12 }, [ali.id]: { total: 3 } })
  render(renderWith(<BkFinished view={finishedView({ seats, isHost: false })} />, { rt: fakeRealtime() }))
  expect(screen.getByRole('heading', { name: 'Berabere: mert ve ayse' })).toBeInTheDocument()
  expect(screen.queryByRole('button', { name: 'Lobiye dön' })).not.toBeInTheDocument()
})
