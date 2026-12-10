import { act, render, screen } from '@testing-library/react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { playingView, roundOverView } from './fixtures'
import { SolvedBanner } from './SolvedBanner'
import type { KarisikView } from './types'

const vibrate = vi.fn()
beforeEach(() => {
  vi.useFakeTimers()
  Object.defineProperty(navigator, 'vibrate', { value: vibrate, configurable: true })
  vibrate.mockClear()
})
afterEach(() => vi.useRealTimers())

const banner = (v: KarisikView) => <SolvedBanner stage={v.stage} solved={v.solved} players={v.players} />

it('pops up when someone gets the word, then goes away', () => {
  const { rerender } = render(banner(playingView()))
  expect(screen.queryByRole('status')).not.toBeInTheDocument()

  rerender(banner(roundOverView()))
  expect(screen.getByRole('status')).toHaveTextContent('ayse doğru bildi! +5')
  expect(vibrate).toHaveBeenCalledTimes(1)
  expect(vibrate).toHaveBeenCalledWith(60)

  rerender(banner(roundOverView()))
  act(() => vi.advanceTimersByTime(2_500))
  expect(screen.queryByRole('status')).not.toBeInTheDocument()
  expect(vibrate).toHaveBeenCalledTimes(1)
})

it('stays away when the screen opens on a finished round', () => {
  render(banner(roundOverView()))
  expect(screen.queryByRole('status')).not.toBeInTheDocument()
  expect(vibrate).not.toHaveBeenCalled()
})

it('stays away when time ran out', () => {
  const { rerender } = render(banner(playingView()))
  rerender(banner(roundOverView({ solved: null })))
  expect(screen.queryByRole('status')).not.toBeInTheDocument()
})
