import { act, render, screen } from '@testing-library/react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { ali, ayse, me, playingView } from './fixtures'
import { ResultFlash } from './ResultFlash'
import * as sound from './sound'

vi.mock('./sound', () => ({ prime: vi.fn(), tension: vi.fn(), win: vi.fn(), lose: vi.fn() }))

beforeEach(() => vi.mocked(sound.win).mockClear())
afterEach(() => vi.useRealTimers())

it('a new result is said for a moment', () => {
  vi.useFakeTimers()
  const { rerender } = render(<ResultFlash view={playingView()} meId={me.id} />)
  rerender(<ResultFlash view={playingView({ lastResult: { seq: 1, user: ali.id, avatar: 'b02', correct: true, points: 11 } })} meId={me.id} />)
  expect(screen.getAllByText("Doğru! ali, Mehmet'miş. +11").length).toBeGreaterThan(0)
  rerender(<ResultFlash view={playingView({ lastResult: { seq: 2, user: ayse.id, avatar: 'b06', correct: false, points: 0 } })} meId={me.id} />)
  expect(screen.getAllByText('Yanlış! ayse elendi').length).toBeGreaterThan(0)
  act(() => vi.advanceTimersByTime(2000))
  expect(screen.queryByText('Yanlış! ayse elendi')).not.toBeInTheDocument()
  expect(sound.win).not.toHaveBeenCalled()
})

it('opening on an old result says nothing', () => {
  render(<ResultFlash view={playingView({ lastResult: { seq: 4, user: ali.id, avatar: 'b02', correct: true, points: 9 } })} meId={me.id} />)
  expect(screen.queryByText(/Doğru!/)).not.toBeInTheDocument()
})

it('my own right guess plays the win', () => {
  const { rerender } = render(<ResultFlash view={playingView()} meId={me.id} />)
  rerender(<ResultFlash view={playingView({ lastResult: { seq: 1, user: me.id, avatar: 'b03', correct: true, points: 12 } })} meId={me.id} />)
  expect(sound.win).toHaveBeenCalledTimes(1)
  expect(screen.getAllByText("Doğru! mert, Elif'miş. +12").length).toBeGreaterThan(0)
})
