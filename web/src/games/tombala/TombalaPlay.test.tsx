import { act, render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { fakeRealtime, renderWith } from '../../test/fakes'
import { drawingView, me } from './fixtures'
import { TombalaPlay } from './TombalaPlay'

beforeEach(() => vi.stubGlobal('fetch', vi.fn(async () => Response.json(me))))
afterEach(() => vi.unstubAllGlobals())

const show = (view = drawingView(), rt = fakeRealtime()) => {
  render(renderWith(<TombalaPlay view={view} />, { rt }))
  return rt
}

describe('TombalaPlay', () => {
  it('shows the last number big', () => {
    show()
    expect(screen.getByLabelText('Son sayı')).toHaveTextContent('50')
  })

  it.each([
    [[1], '1. Çinko!'],
    [[1, 2], '1. ve 2. Çinko!'],
    [[2, 3], 'Tombala!'],
  ] as const)('names the claim button for %j', async (claimable, label) => {
    const rt = show(drawingView({ claimable: [...claimable] }))
    await userEvent.click(screen.getByRole('button', { name: label }))
    expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'claim', {})
  })

  it('marks and unmarks drawn numbers on my card', async () => {
    const rt = show()
    await userEvent.click(screen.getByRole('button', { name: '3' }))
    await userEvent.click(screen.getByRole('button', { name: '21' }))
    expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'mark', { card: 0, number: 3 })
    expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'unmark', { card: 0, number: 21 })
  })

  it('gives the draw button only to the host', async () => {
    show()
    expect(screen.queryByRole('button', { name: /Sayı çek/ })).not.toBeInTheDocument()
  })

  it('lets the host draw', async () => {
    const rt = show(drawingView({}, { isHost: true }))
    await userEvent.click(screen.getByRole('button', { name: 'Sayı çek' }))
    expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'draw', {})
  })

  it('holds the draw while someone can claim', () => {
    show(drawingView({ drawBlockedMs: 12000 }, { isHost: true }))
    const button = screen.getByRole('button', { name: /Çinko bekleniyor/ })
    expect(button).toBeDisabled()
    expect(button).toHaveTextContent('12')
  })

  it('tells a spectator they are watching', () => {
    show(drawingView({ participant: false, myCards: [] }))
    expect(screen.getByText('Bu elde kartın yok, izliyorsun.')).toBeInTheDocument()
  })

  it('restarts the draw cooldown on every new state, even when the remaining time is the same', () => {
    vi.useFakeTimers()
    try {
      const rt = fakeRealtime()
      const view = () => drawingView({ drawCooldownMs: 3000 }, { isHost: true })
      const { rerender } = render(renderWith(<TombalaPlay view={view()} />, { rt }))
      act(() => vi.advanceTimersByTime(3300))
      expect(screen.getByRole('button', { name: 'Sayı çek' })).toBeEnabled()

      rerender(renderWith(<TombalaPlay view={view()} />, { rt }))

      expect(screen.getByRole('button', { name: /Sayı çek/ })).toBeDisabled()
    } finally {
      vi.useRealTimers()
    }
  })

  it('waits out the cooldown before showing the results too', () => {
    show(drawingView({ tombalaWon: true, drawCooldownMs: 2000 }, { isHost: true }))
    expect(screen.getByRole('button', { name: /Sonuçları göster/ })).toBeDisabled()
  })

  it('offers the results once all 90 numbers are out', () => {
    show(drawingView({ drawn: Array.from({ length: 90 }, (_, i) => i + 1), drawCooldownMs: 0 }, { isHost: true }))

    expect(screen.getByRole('button', { name: 'Sonuçları göster' })).toBeEnabled()
  })
})
