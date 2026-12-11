import { render, screen, waitFor, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { fakeRealtime, renderWith } from '../../test/fakes'
import { ayse, me, playingView, roundOverView } from './fixtures'
import { KarisikRound } from './KarisikRound'
import type { KarisikView } from './types'

beforeEach(() => vi.stubGlobal('fetch', vi.fn(async () => Response.json({ token: 't', user: me }))))
afterEach(() => vi.unstubAllGlobals())

const guessCalls = (rt: ReturnType<typeof fakeRealtime>) =>
  (rt.invoke as ReturnType<typeof vi.fn>).mock.calls.filter((c) => c[1] === 'guess')

async function show(view: KarisikView = playingView(), rt = fakeRealtime()) {
  const r = render(renderWith(<KarisikRound view={view} />, { rt }))
  await screen.findByText('Kelime 3/10')
  return { rt, ...r }
}

const slots = () => within(screen.getByLabelText('Cevap')).getAllByRole('listitem')
const tiles = () => within(screen.getByLabelText('Karışık harfler')).getAllByRole('listitem')

it('shows the word number, the letters, empty answer boxes and the clock', async () => {
  await show()
  expect(tiles().map((t) => t.textContent)).toEqual(['L', 'E', 'M', 'K', 'A'])
  expect(slots()).toHaveLength(5)
  for (const s of slots()) expect(s).toHaveAccessibleName('boş')
  expect(screen.getByRole('timer', { name: 'Kalan süre' })).toHaveTextContent('45')
  expect(screen.getByLabelText('Kalan süre')).not.toHaveClass('text-brick')
  expect(screen.getByText('Şimdi bilen 5 puan alır')).toBeInTheDocument()
})

it('turns the clock red in the last ten seconds', async () => {
  await show(playingView({ remainingMs: 9_000, hint: 'k' }))
  expect(screen.getByLabelText('Kalan süre')).toHaveTextContent('9')
  expect(screen.getByLabelText('Kalan süre')).toHaveClass('text-brick')
})

it('the hint fills the first box, dims one letter and lowers the points', async () => {
  await show(playingView({ remainingMs: 20_000, hint: 'k' }))
  expect(slots()[0]).toHaveAccessibleName('K')
  expect(slots()[0]).toHaveTextContent('K')
  expect(slots()[1]).toHaveAccessibleName('boş')
  const dimmed = tiles().filter((t) => t.dataset.dim === 'true')
  expect(dimmed.map((t) => t.textContent)).toEqual(['K'])
  expect(screen.getByText('Şimdi bilen 4 puan alır')).toBeInTheDocument()
})

it('Enter sends the guess, clears the box and keeps focus there', async () => {
  const { rt } = await show()
  const box = screen.getByRole('textbox', { name: 'Tahmin' })
  await userEvent.type(box, 'Kalem{Enter}')
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'guess', { round: 3, text: 'Kalem' })
  expect(box).toHaveValue('')
  expect(box).toHaveFocus()
})

it('the send button sends too', async () => {
  const { rt } = await show()
  await userEvent.type(screen.getByRole('textbox', { name: 'Tahmin' }), 'melek')
  await userEvent.click(screen.getByRole('button', { name: 'Gönder' }))
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'guess', { round: 3, text: 'melek' })
})

it('an empty guess is not sent', async () => {
  const { rt } = await show()
  await userEvent.type(screen.getByRole('textbox', { name: 'Tahmin' }), '   {Enter}')
  expect(guessCalls(rt)).toHaveLength(0)
  expect(screen.getByRole('button', { name: 'Gönder' })).toBeDisabled()
})

it('waits out the cooldown before the next guess', async () => {
  const { rt } = await show(playingView({ cooldownMs: 800 }))
  await userEvent.type(screen.getByRole('textbox', { name: 'Tahmin' }), 'kalem{Enter}')
  expect(guessCalls(rt)).toHaveLength(0)
  expect(screen.getByRole('button', { name: 'Gönder' })).toBeDisabled()
})

it('the guess box is set for typing Turkish words', async () => {
  await show()
  const box = screen.getByRole('textbox', { name: 'Tahmin' })
  expect(box).toHaveAttribute('autocapitalize', 'none')
  expect(box).toHaveAttribute('autocorrect', 'off')
  expect(box).toHaveAttribute('spellcheck', 'false')
  expect(box).toHaveAttribute('maxlength', '20')
})

it('the feed shows who guessed what, mine marked, the right one green', async () => {
  await show(roundOverView({ stage: 'playing', word: null, remainingMs: 30_000 }))
  const log = screen.getByRole('log', { name: 'Tahminler' })
  const rows = within(log).getAllByRole('listitem')
  expect(rows).toHaveLength(3)
  expect(rows[0]).toHaveTextContent('ayse')
  expect(rows[0]).toHaveTextContent('kelam')
  expect(rows[0].dataset.mine).toBe('false')
  expect(rows[1]).toHaveTextContent('ali')
  expect(rows[1]).toHaveTextContent('Lekam')
  expect(rows[1].dataset.mine).toBe('true')
  expect(rows[2]).toHaveTextContent(ayse.username)
  expect(rows[2]).toHaveTextContent('doğru bildi, +5')
  expect(rows[2].dataset.correct).toBe('true')
  expect(rows[0].dataset.correct).toBe('false')
})

it('a spectator sees the feed but no guess box', async () => {
  await show(playingView({ isPlayer: false }))
  expect(screen.queryByRole('textbox', { name: 'Tahmin' })).not.toBeInTheDocument()
  expect(screen.getByText('İzliyorsun')).toBeInTheDocument()
  expect(within(screen.getByRole('log', { name: 'Tahminler' })).getAllByRole('listitem')).toHaveLength(2)
})

it('a half-typed guess does not carry over to the next word', async () => {
  const { rerender } = await show()
  await userEvent.type(screen.getByRole('textbox', { name: 'Tahmin' }), 'kal')
  rerender(renderWith(<KarisikRound view={roundOverView()} />, { rt: fakeRealtime() }))
  rerender(renderWith(<KarisikRound view={playingView({ round: 4, feed: [] })} />, { rt: fakeRealtime() }))
  expect(await screen.findByRole('textbox', { name: 'Tahmin' })).toHaveValue('')
})

it('a new word puts the cursor in the guess box', async () => {
  const { rerender } = await show(roundOverView())
  rerender(renderWith(<KarisikRound view={playingView({ round: 4, feed: [] })} />, { rt: fakeRealtime() }))
  expect(await screen.findByRole('textbox', { name: 'Tahmin' })).toHaveFocus()
})

it('a refused guess comes back into the box', async () => {
  const rt = fakeRealtime({ invoke: vi.fn(async () => 'Biraz bekle.') as unknown as ReturnType<typeof fakeRealtime>['invoke'] })
  await show(playingView(), rt)
  const box = screen.getByRole('textbox', { name: 'Tahmin' })
  await userEvent.type(box, 'kalem{Enter}')
  await waitFor(() => expect(box).toHaveValue('kalem'))
})

describe('round over', () => {
  it('closes the guess box, fills the answer and keeps the feed', async () => {
    await show(roundOverView())
    expect(screen.queryByRole('textbox', { name: 'Tahmin' })).not.toBeInTheDocument()
    expect(slots().map((s) => s.textContent).join('')).toBe('KALEM')
    expect(within(screen.getByRole('log', { name: 'Tahminler' })).getAllByRole('listitem')).toHaveLength(3)
    expect(screen.queryByText('Süre doldu')).not.toBeInTheDocument()
  })

  it('shows short standings, ties sharing a place', async () => {
    await show(roundOverView())
    const list = screen.getByRole('list', { name: 'Sıralama' })
    const rows = within(list).getAllByRole('listitem')
    expect(rows[0]).toHaveAccessibleName('1. ayse, 17 puan')
    expect(rows.slice(1, 3).map((r) => r.getAttribute('aria-label')).sort()).toEqual(['2. ali, 7 puan', '2. veli, 7 puan'])
    expect(rows[3]).toHaveAccessibleName('4. can, 0 puan')
  })

  it('the host moves to the next word', async () => {
    const { rt } = await show(roundOverView({ isHost: true }))
    await userEvent.click(screen.getByRole('button', { name: 'Sonraki kelime' }))
    expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'next', { round: 3 })
  })

  it('a double tap on next sends it once', async () => {
    let release: (v: string) => void = () => {}
    const invoke = vi.fn(() => new Promise<string>((r) => (release = r)))
    const rt = fakeRealtime({ invoke: invoke as unknown as ReturnType<typeof fakeRealtime>['invoke'] })
    await show(roundOverView({ isHost: true }), rt)
    const next = screen.getByRole('button', { name: 'Sonraki kelime' })
    await userEvent.click(next)
    await userEvent.click(next)
    expect(invoke.mock.calls.filter((c) => (c as unknown[])[1] === 'next')).toHaveLength(1)
    release('ok')
  })

  it('after the last word the button shows the results', async () => {
    render(renderWith(<KarisikRound view={roundOverView({ isHost: true, round: 10 })} />, { rt: fakeRealtime() }))
    expect(await screen.findByRole('button', { name: 'Sonuçları gör' })).toBeInTheDocument()
  })

  it('others wait for the host', async () => {
    await show(roundOverView())
    expect(screen.queryByRole('button', { name: 'Sonraki kelime' })).not.toBeInTheDocument()
    expect(screen.getByText('Oda sahibi sonraki kelimeye geçecek.')).toBeInTheDocument()
  })

  it('on a short screen the column is lined up again when the word ends, so the next button is in sight', async () => {
    vi.stubGlobal('innerHeight', 400)
    const scroll = vi.fn()
    Element.prototype.scrollIntoView = scroll
    const rt = fakeRealtime()
    const { rerender } = await show(playingView(), rt)
    scroll.mockClear()
    rerender(renderWith(<KarisikRound view={roundOverView({ isHost: true })} />, { rt }))
    expect(screen.getByRole('button', { name: 'Sonraki kelime' })).toBeInTheDocument()
    expect(scroll).toHaveBeenCalledWith({ block: 'end' })
    delete (Element.prototype as { scrollIntoView?: unknown }).scrollIntoView
  })

  it('when nobody got it: time is up and the word is shown', async () => {
    await show(roundOverView({ solved: null, feed: playingView().feed }))
    const rows = within(screen.getByRole('log', { name: 'Tahminler' })).getAllByRole('listitem')
    expect(rows.at(-1)).toHaveTextContent('Süre doldu')
    expect(screen.getByText('Kelime: kalem')).toBeInTheDocument()
  })
})
