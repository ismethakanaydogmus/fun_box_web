import { act, render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { fakeRealtime, renderWith } from '../../test/fakes'
import { me, turnView } from './fixtures'
import { TabuTurn } from './TabuTurn'

const mask = '✱✱✱✱✱'

beforeEach(() => vi.stubGlobal('fetch', vi.fn(async () => Response.json(me))))
afterEach(() => vi.unstubAllGlobals())

const show = (view = turnView(), rt = fakeRealtime()) => {
  const r = render(renderWith(<TabuTurn view={view} />, { rt }))
  return { rt, ...r }
}

it('narrator sees the card with Doğru and Pas', async () => {
  const { rt } = show()

  expect(screen.getByRole('heading', { name: 'Buzdolabı' })).toBeInTheDocument()
  expect(screen.getByText('Dondurucu')).toBeInTheDocument()
  await userEvent.click(screen.getByRole('button', { name: 'Doğru' }))
  await userEvent.click(screen.getByRole('button', { name: 'Pas (2)' }))

  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'correct', { seq: 3 })
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'pass', { seq: 3 })
  expect(screen.queryByRole('button', { name: 'Tabu!' })).not.toBeInTheDocument()
})

it('pass button disables when no passes are left', () => {
  show(turnView({ passesLeft: 0 }))
  expect(screen.getByRole('button', { name: 'Pas (0)' })).toBeDisabled()
})

it('opponent gets the big Tabu button', async () => {
  const { rt } = show(turnView({ role: 'opponent' }))

  expect(screen.getByRole('heading', { name: 'Buzdolabı' })).toBeInTheDocument()
  await userEvent.click(screen.getByRole('button', { name: 'Tabu!' }))

  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'taboo', { seq: 3 })
  expect(screen.queryByRole('button', { name: 'Doğru' })).not.toBeInTheDocument()
})

it('teammate sees only the masked card', () => {
  show(turnView({ role: 'teammate', card: { word: mask, forbidden: [mask, mask, mask, mask, mask] } }))

  expect(screen.getByText('Tahmin et!')).toBeInTheDocument()
  expect(screen.getAllByText(mask)).toHaveLength(6)
  expect(screen.queryByRole('button', { name: /Tabu|Doğru|Pas/ })).not.toBeInTheDocument()
})

it('spectator sees no card', () => {
  show(turnView({ role: 'spectator', card: null }))

  expect(screen.getByText('Oyun devam ediyor, bu eli izliyorsun.')).toBeInTheDocument()
  expect(screen.queryByRole('heading', { name: 'Buzdolabı' })).not.toBeInTheDocument()
})

it('narrator phone vibrates when the taboo count rises, not on opening', () => {
  const vibrate = vi.fn()
  vi.stubGlobal('navigator', { ...navigator, vibrate })
  const rt = fakeRealtime()
  const { rerender } = show(turnView({ taboo: 1 }), rt)
  expect(vibrate).not.toHaveBeenCalled()

  rerender(renderWith(<TabuTurn view={turnView({ taboo: 2 })} />, { rt }))

  expect(vibrate).toHaveBeenCalledWith(200)
})

it('counts down and restarts on every new state', () => {
  vi.useFakeTimers()
  try {
    const rt = fakeRealtime()
    const { rerender } = show(turnView(), rt)
    expect(screen.getByLabelText('Kalan süre')).toHaveTextContent('42')
    act(() => vi.advanceTimersByTime(2000))
    expect(screen.getByLabelText('Kalan süre')).toHaveTextContent('40')

    rerender(renderWith(<TabuTurn view={turnView()} />, { rt }))

    expect(screen.getByLabelText('Kalan süre')).toHaveTextContent('42')
  } finally {
    vi.useRealTimers()
  }
})

it('says when the narrator is disconnected', () => {
  show(turnView({ role: 'opponent', paused: true }))
  expect(screen.getByText('Anlatıcının bağlantısı koptu, süre durdu.')).toBeInTheDocument()
})
