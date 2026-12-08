import { render, screen } from '@testing-library/react'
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
})
