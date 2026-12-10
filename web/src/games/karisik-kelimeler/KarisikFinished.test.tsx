import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { fakeRealtime, renderWith } from '../../test/fakes'
import { ayse, can, finishedView, me, players } from './fixtures'
import { KarisikFinished } from './KarisikFinished'

beforeEach(() => vi.stubGlobal('fetch', vi.fn(async () => Response.json({ token: 't', user: me }))))
afterEach(() => vi.unstubAllGlobals())

it('names the winner and ranks everyone', async () => {
  render(renderWith(<KarisikFinished view={finishedView()} />, { rt: fakeRealtime() }))
  expect(await screen.findByRole('heading', { name: 'ayse kazandı!' })).toBeInTheDocument()
  const rows = within(screen.getByRole('list', { name: 'Sıralama' })).getAllByRole('listitem')
  expect(rows[0]).toHaveAccessibleName('1. ayse, 17 puan')
  expect(rows).toHaveLength(4)
})

it('a tie names everyone on top', async () => {
  const view = finishedView({ players: players({ [ayse.id]: 9, [can.id]: 9 }), winners: [ayse.id, can.id] })
  render(renderWith(<KarisikFinished view={view} />, { rt: fakeRealtime() }))
  expect(await screen.findByRole('heading', { name: 'Berabere: ayse ve can' })).toBeInTheDocument()
})

it('the host takes the room back to the lobby', async () => {
  const rt = fakeRealtime()
  render(renderWith(<KarisikFinished view={finishedView({ isHost: true })} />, { rt }))
  await userEvent.click(await screen.findByRole('button', { name: 'Lobiye dön' }))
  expect(rt.invoke).toHaveBeenCalledWith('EndGame')
})

it('others wait for the host', async () => {
  render(renderWith(<KarisikFinished view={finishedView()} />, { rt: fakeRealtime() }))
  expect(await screen.findByText('Oda sahibi lobiye dönünce yeni oyun seçilir.')).toBeInTheDocument()
})
