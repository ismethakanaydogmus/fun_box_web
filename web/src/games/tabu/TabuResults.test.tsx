import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { fakeRealtime, renderWith } from '../../test/fakes'
import { finishedView, me } from './fixtures'
import { TabuResults } from './TabuResults'

beforeEach(() => vi.stubGlobal('fetch', vi.fn(async () => Response.json(me))))
afterEach(() => vi.unstubAllGlobals())

it('names the winner and lets the host return to the lobby', async () => {
  const rt = fakeRealtime()
  render(renderWith(<TabuResults view={finishedView([0], { isHost: true })} />, { rt }))

  expect(screen.getByRole('heading', { name: 'Kartallar kazandı!' })).toBeInTheDocument()
  expect(screen.getByRole('list', { name: 'Puanlar' })).toHaveTextContent('Kartallar4')
  await userEvent.click(screen.getByRole('button', { name: 'Lobiye dön' }))

  expect(rt.invoke).toHaveBeenCalledWith('EndGame')
})

it('shows a draw', () => {
  render(renderWith(<TabuResults view={finishedView([0, 1])} />, { rt: fakeRealtime() }))

  expect(screen.getByRole('heading', { name: 'Berabere!' })).toBeInTheDocument()
  expect(screen.queryByRole('button', { name: 'Lobiye dön' })).not.toBeInTheDocument()
})
