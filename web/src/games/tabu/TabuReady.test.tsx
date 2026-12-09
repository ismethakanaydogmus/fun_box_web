import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { fakeRealtime, renderWith } from '../../test/fakes'
import { me, readyView } from './fixtures'
import { TabuReady } from './TabuReady'

beforeEach(() => vi.stubGlobal('fetch', vi.fn(async () => Response.json(me))))
afterEach(() => vi.unstubAllGlobals())

it('shows the last turn: known, passed, taboo and the card time ran out on', () => {
  render(renderWith(<TabuReady view={readyView()} />, { rt: fakeRealtime() }))

  const last = screen.getByRole('region', { name: 'ali anlattı' })
  expect(within(within(last).getByRole('list', { name: 'Bilinen' })).getAllByRole('listitem').map((li) => li.textContent)).toEqual(['Mantı', 'Simit'])
  expect(within(last).getByRole('list', { name: 'Pas' })).toHaveTextContent('Volkan')
  expect(within(last).getByRole('list', { name: 'Tabu' })).toHaveTextContent('Arı')
  expect(within(last).getByRole('list', { name: 'Süre bitti' })).toHaveTextContent('Penguen')
  expect(within(last).getByText('+1 puan')).toBeInTheDocument()
})

it('only the next narrator gets Hazırım', async () => {
  const rt = fakeRealtime()
  const { unmount } = render(renderWith(<TabuReady view={readyView(false)} />, { rt }))
  expect(screen.getByText('Sıradaki anlatıcı: ayse')).toBeInTheDocument()
  expect(screen.queryByRole('button', { name: 'Hazırım' })).not.toBeInTheDocument()
  unmount()

  render(renderWith(<TabuReady view={readyView(true)} />, { rt }))
  await userEvent.click(screen.getByRole('button', { name: 'Hazırım' }))

  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'ready', {})
})

it('shows the scores and no summary before the first turn', () => {
  render(renderWith(<TabuReady view={readyView(false, null)} />, { rt: fakeRealtime() }))

  const scores = screen.getByRole('list', { name: 'Puanlar' })
  expect(scores).toHaveTextContent('Kartallar4')
  expect(scores).toHaveTextContent('Aslanlar2')
  expect(screen.queryByRole('region', { name: /anlattı/ })).not.toBeInTheDocument()
  expect(screen.getByText('Hedef: 30 puan')).toBeInTheDocument()
})
