import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { fakeRealtime, renderWith } from '../../test/fakes'
import { ayse, can, finishedView, me } from './fixtures'
import { SonKartFinished } from './SonKartFinished'

beforeEach(() => vi.stubGlobal('fetch', vi.fn(async () => Response.json({ token: 't', user: me }))))
afterEach(() => vi.unstubAllGlobals())

it('names the winner and shows the ranking', () => {
  render(renderWith(<SonKartFinished view={finishedView()} />, { rt: fakeRealtime() }))
  expect(screen.getByRole('heading', { name: 'ayse kazandı!' })).toBeInTheDocument()
  const rows = within(screen.getByRole('list', { name: 'Sıralama' })).getAllByRole('listitem')
  expect(rows.map((r) => r.getAttribute('aria-label'))).toEqual(['1. ayse, 312 puan', '2. ali, 140 puan', '2. can, 140 puan', '4. veli, 0 puan'])
})

it('a tie', () => {
  render(renderWith(<SonKartFinished view={finishedView({ winners: [ayse.id, can.id] })} />, { rt: fakeRealtime() }))
  expect(screen.getByRole('heading', { name: 'Berabere: ayse ve can' })).toBeInTheDocument()
})

it('the host goes back to the lobby', async () => {
  const rt = fakeRealtime()
  render(renderWith(<SonKartFinished view={finishedView({ isHost: true })} />, { rt }))
  await userEvent.click(screen.getByRole('button', { name: 'Lobiye dön' }))
  expect(rt.invoke).toHaveBeenCalledWith('EndGame')
})

it('others wait for the host', () => {
  render(renderWith(<SonKartFinished view={finishedView()} />, { rt: fakeRealtime() }))
  expect(screen.getByText('Oda sahibi lobiye dönünce yeni oyun seçilir.')).toBeInTheDocument()
})

it('with nobody left at the table there is no winner to name', () => {
  render(renderWith(<SonKartFinished view={finishedView({ winners: [], seats: [], result: null })} />, { rt: fakeRealtime() }))
  expect(screen.getByRole('heading', { name: 'Oyun bitti' })).toBeInTheDocument()
})
