import { fireEvent, render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { expect, it } from 'vitest'
import { ayse, feed, me, players } from './fixtures'
import { Feed } from './parts'
import type { FeedRow } from './types'

const row = (id: number): FeedRow => ({ id, user: ayse.id, text: `deneme${id}`, correct: false, points: 0 })

/** jsdom has no layout: give the log a size, as a phone would. */
function sized(log: HTMLElement, scrollHeight: number, scrollTop: number) {
  Object.defineProperty(log, 'clientHeight', { configurable: true, value: 300 })
  Object.defineProperty(log, 'scrollHeight', { configurable: true, value: scrollHeight })
  log.scrollTop = scrollTop
}

const show = (rows: FeedRow[]) => <Feed rows={rows} players={players()} meId={me.id} />

it('follows the newest guess while I am at the bottom', () => {
  const { rerender } = render(show(feed))
  const log = screen.getByRole('log', { name: 'Tahminler' })
  sized(log, 1000, 700)
  fireEvent.scroll(log)
  rerender(show([...feed, row(3)]))
  expect(log.scrollTop).toBe(1000)
  expect(screen.queryByRole('button', { name: 'En yeni tahminler' })).not.toBeInTheDocument()
})

it('lets me read older guesses: no jump, a button to the newest', async () => {
  const { rerender } = render(show(feed))
  const log = screen.getByRole('log', { name: 'Tahminler' })
  sized(log, 1000, 100)
  fireEvent.scroll(log)
  rerender(show([...feed, row(3)]))
  expect(log.scrollTop).toBe(100)

  await userEvent.click(screen.getByRole('button', { name: 'En yeni tahminler' }))
  expect(log.scrollTop).toBe(1000)
  fireEvent.scroll(log)
  expect(screen.queryByRole('button', { name: 'En yeni tahminler' })).not.toBeInTheDocument()
})

it('my own guess always brings me to the bottom', () => {
  const { rerender } = render(show(feed))
  const log = screen.getByRole('log', { name: 'Tahminler' })
  sized(log, 1000, 100)
  fireEvent.scroll(log)
  rerender(show([...feed, { ...row(3), user: me.id }]))
  expect(log.scrollTop).toBe(1000)
})
