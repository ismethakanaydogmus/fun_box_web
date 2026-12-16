import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { fakeRealtime, renderWith } from '../../test/fakes'
import { Board } from './Board'
import { me, playingView } from './fixtures'
import type { BkView } from './types'
import { useFlips } from './useFlips'

beforeEach(() => vi.stubGlobal('fetch', vi.fn(async () => Response.json({ token: 't', user: me }))))
afterEach(() => vi.unstubAllGlobals())

function Flippable({ view }: { view: BkView }) {
  const { down, toggle } = useFlips(view)
  return <Board board={view.board} down={down} onToggle={toggle} />
}

it('lowers a person at once and tells the server; a second tap lifts them', async () => {
  const rt = fakeRealtime()
  render(renderWith(<Flippable view={playingView()} />, { rt }))
  expect(screen.getByText('Kalan 24')).toBeInTheDocument()
  const zeynep = screen.getByRole('button', { name: 'Zeynep' })
  expect(zeynep).toHaveAttribute('aria-pressed', 'false')

  await userEvent.click(zeynep)
  expect(zeynep).toHaveAttribute('aria-pressed', 'true')
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'flip', { hand: 1, avatar: 'b01', down: true })
  expect(screen.getByText('Kalan 23')).toBeInTheDocument()

  await userEvent.click(zeynep)
  expect(zeynep).toHaveAttribute('aria-pressed', 'false')
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'flip', { hand: 1, avatar: 'b01', down: false })
  expect(screen.getByText('Kalan 24')).toBeInTheDocument()
})

it("shows the server's lowered people and starts clean on a new hand", () => {
  const rt = fakeRealtime()
  const { rerender } = render(renderWith(<Flippable view={playingView({ down: ['b03', 'b04'] })} />, { rt }))
  expect(screen.getByRole('button', { name: 'Elif' })).toHaveAttribute('aria-pressed', 'true')
  expect(screen.getByText('Kalan 22')).toBeInTheDocument()
  rerender(renderWith(<Flippable view={playingView({ hand: 2, down: [] })} />, { rt }))
  expect(screen.getByRole('button', { name: 'Elif' })).toHaveAttribute('aria-pressed', 'false')
})

it('picking: a tap picks the person, lowered ones too, and flips nothing', async () => {
  const rt = fakeRealtime()
  const onPick = vi.fn()
  render(renderWith(<Board board={playingView().board} down={new Set(['b02'])} onToggle={vi.fn()} picking onPick={onPick} />, { rt }))
  await userEvent.click(screen.getByRole('button', { name: 'Mehmet' }))
  expect(onPick).toHaveBeenCalledWith('b02')
})

it('stands everyone on shelves', () => {
  render(renderWith(<Board board={playingView().board} down={new Set()} onToggle={vi.fn()} />, { rt: fakeRealtime() }))
  const shelves = screen.getAllByRole('list', { name: /^Raf \d$/ })
  expect(shelves.length).toBeGreaterThan(1)
  expect(shelves.reduce((n, s) => n + s.querySelectorAll('button').length, 0)).toBe(24)
})

it('a lowered card shows its back and keeps its whole place to be tapped', () => {
  render(renderWith(<Board board={playingView().board} down={new Set(['b01'])} onToggle={vi.fn()} />, { rt: fakeRealtime() }))
  const zeynep = screen.getByRole('button', { name: 'Zeynep' })
  expect(zeynep.querySelector('img')).toBeNull()
  expect(zeynep.querySelector('[data-back]')).not.toBeNull()
  const mehmet = screen.getByRole('button', { name: 'Mehmet' })
  expect(zeynep.style.width).toBe(mehmet.style.width)
  expect(zeynep.style.height).toBe(mehmet.style.height)
})
