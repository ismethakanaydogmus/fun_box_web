import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { fakeRealtime, renderWith } from '../../test/fakes'
import { drawingView, host, me, ticket } from './fixtures'
import { TombalaResults } from './TombalaResults'

beforeEach(() => vi.stubGlobal('fetch', vi.fn(async () => Response.json(me))))
afterEach(() => vi.unstubAllGlobals())

const winners = [
  { stage: 1 as const, user: me, cardIndex: 0, card: { ...ticket, marked: [3, 21, 45, 63, 81] } },
  { stage: 3 as const, user: host, cardIndex: 0, card: { ...ticket, marked: ticket.rows.flat().filter(Boolean) } },
]

it('lists every stage winner with their card', () => {
  render(renderWith(<TombalaResults view={drawingView({ winners, tombalaWon: true })} />, { rt: fakeRealtime() }))

  expect(screen.getByRole('heading', { name: '1. Çinko' })).toBeInTheDocument()
  expect(screen.getByRole('heading', { name: 'Tombala' })).toBeInTheDocument()
  expect(screen.getByText('ali')).toBeInTheDocument()
  expect(screen.getByText('veli')).toBeInTheDocument()
  expect(screen.getAllByRole('grid', { name: 'Tombala kartı' })).toHaveLength(2)
  expect(screen.queryByRole('button', { name: 'Lobiye dön' })).not.toBeInTheDocument()
})

it('lets the host return everyone to the lobby', async () => {
  const rt = fakeRealtime()
  render(renderWith(<TombalaResults view={drawingView({ winners }, { isHost: true })} />, { rt }))

  await userEvent.click(screen.getByRole('button', { name: 'Lobiye dön' }))

  expect(rt.invoke).toHaveBeenCalledWith('EndGame')
})
