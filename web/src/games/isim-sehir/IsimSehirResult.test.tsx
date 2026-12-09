import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { fakeRealtime, renderWith } from '../../test/fakes'
import { ayse, host, me, resultView } from './fixtures'
import { IsimSehirResult } from './IsimSehirResult'

beforeEach(() => vi.stubGlobal('fetch', vi.fn(async () => Response.json({ token: 't', user: me }))))
afterEach(() => vi.unstubAllGlobals())

it('ranks players by total with this round’s points', async () => {
  render(renderWith(<IsimSehirResult view={resultView()} />, { rt: fakeRealtime() }))

  const rows = within(await screen.findByRole('list', { name: 'Sıralama' })).getAllByRole('listitem')
  expect(rows.map((r) => r.textContent)).toEqual([
    expect.stringMatching(new RegExp(`${host.username}.*\\+15.*35`)),
    expect.stringMatching(new RegExp(`${me.username}.*\\+10.*25`)),
    expect.stringMatching(new RegExp(`${ayse.username}.*\\+10.*15`)),
  ])
  expect(screen.getByText('Oda sahibi sonraki turu başlatacak.')).toBeInTheDocument()
})

it('the host starts the next round', async () => {
  const rt = fakeRealtime()
  render(renderWith(<IsimSehirResult view={resultView({ isHost: true })} />, { rt }))

  await userEvent.click(await screen.findByRole('button', { name: 'Sonraki tur' }))

  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'next', {})
})

it('after the last round the host sees the final results button', async () => {
  render(renderWith(<IsimSehirResult view={resultView({ isHost: true, round: 5 })} />, { rt: fakeRealtime() }))
  expect(await screen.findByRole('button', { name: 'Sonuçları gör' })).toBeInTheDocument()
})

it('the finish names the winner and the host returns to the lobby', async () => {
  const rt = fakeRealtime()
  render(renderWith(<IsimSehirResult view={resultView({ stage: 'finished', isHost: true, winners: [host.id] })} />, { rt }))

  expect(await screen.findByRole('heading', { name: `${host.username} kazandı!` })).toBeInTheDocument()
  await userEvent.click(screen.getByRole('button', { name: 'Lobiye dön' }))
  expect(rt.invoke).toHaveBeenCalledWith('EndGame')
})

it('a tie names everyone who shares the top', async () => {
  render(renderWith(<IsimSehirResult view={resultView({ stage: 'finished', winners: [host.id, me.id] })} />, { rt: fakeRealtime() }))
  expect(await screen.findByRole('heading', { name: `Berabere: ${host.username} ve ${me.username}` })).toBeInTheDocument()
})
