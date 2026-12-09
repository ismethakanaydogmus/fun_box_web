import { act, render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { fakeRealtime, renderWith } from '../../test/fakes'
import { ayse, host, me, writingView } from './fixtures'
import { IsimSehirWriting } from './IsimSehirWriting'

beforeEach(() => {
  vi.useFakeTimers({ shouldAdvanceTime: true })
  vi.stubGlobal('fetch', vi.fn(async () => Response.json({ token: 't', user: me })))
})
afterEach(() => {
  vi.useRealTimers()
  vi.unstubAllGlobals()
})

const setup = () => userEvent.setup({ advanceTimers: vi.advanceTimersByTime })
const field = (name: string) => screen.getByRole('textbox', { name })
const answerCalls = (rt: ReturnType<typeof fakeRealtime>) =>
  (rt.invoke as ReturnType<typeof vi.fn>).mock.calls.filter((c) => c[1] === 'answer')

async function show(view = writingView(), rt = fakeRealtime()) {
  const r = render(renderWith(<IsimSehirWriting view={view} />, { rt }))
  await screen.findByRole('textbox', { name: 'İsim' })
  return { rt, ...r }
}

it('shows the letter, timer and one field per category with mobile keyboard hints', async () => {
  await show()

  expect(screen.getByLabelText('Harf')).toHaveTextContent('K')
  expect(screen.getByLabelText('Kalan süre')).toHaveTextContent('60')
  const fields = screen.getAllByRole('textbox')
  expect(fields).toHaveLength(3)
  for (const f of fields) {
    expect(f).toHaveAttribute('autocapitalize', 'words')
    expect(f).toHaveAttribute('autocomplete', 'off')
    expect(f).toHaveAttribute('autocorrect', 'off')
    expect(f).toHaveAttribute('spellcheck', 'false')
    expect(f).toHaveAttribute('maxlength', '30')
  }
  expect(fields[0]).toHaveAttribute('enterkeyhint', 'next')
  expect(fields[2]).toHaveAttribute('enterkeyhint', 'done')
})

it('debounces answers by 300ms', async () => {
  const { rt } = await show()
  const user = setup()

  await user.type(field('İsim'), 'Kaan')
  expect(answerCalls(rt)).toHaveLength(0)

  await act(() => vi.advanceTimersByTimeAsync(300))

  expect(answerCalls(rt)).toEqual([['GameAction', 'answer', { round: 2, category: 'isim', text: 'Kaan' }]])
})

it('Enter moves to the next field, and leaves the last one', async () => {
  await show()
  const user = setup()

  await user.click(field('İsim'))
  await user.keyboard('{Enter}')
  expect(field('Şehir')).toHaveFocus()

  await user.click(field('Ülke'))
  await user.keyboard('{Enter}')
  expect(field('Ülke')).not.toHaveFocus()
})

it('warns when the answer does not start with the letter', async () => {
  await show()
  await setup().type(field('İsim'), 'Ali')

  expect(screen.getByText('K ile başlamalı')).toBeInTheDocument()
})

it('Bitti is disabled until every field starts with the letter', async () => {
  await show(writingView({ mine: { isim: 'Kaan', sehir: 'Kars' } }))
  expect(screen.getByRole('button', { name: 'Bitti!' })).toBeDisabled()

  await setup().type(field('Ülke'), 'Kenya')

  expect(screen.getByRole('button', { name: 'Bitti!' })).toBeEnabled()
})

it('Bitti sends the pending answer first', async () => {
  const { rt } = await show(writingView({ mine: { isim: 'Kaan', sehir: 'Kars' } }))
  const user = setup()

  await user.type(field('Ülke'), 'Kenya')
  await user.click(screen.getByRole('button', { name: 'Bitti!' }))

  const calls = (rt.invoke as ReturnType<typeof vi.fn>).mock.calls.map((c) => c[1])
  expect(calls.indexOf('answer')).toBeGreaterThanOrEqual(0)
  expect(calls.indexOf('answer')).toBeLessThan(calls.indexOf('done'))
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'done', { round: 2 })
})

it('the final countdown vibrates once and turns the bar red', async () => {
  const vibrate = vi.fn()
  Object.defineProperty(navigator, 'vibrate', { value: vibrate, configurable: true })
  const { rerender, rt } = await show()

  rerender(renderWith(<IsimSehirWriting view={writingView({ final: true, remainingMs: 10_000 })} />, { rt }))
  rerender(renderWith(<IsimSehirWriting view={writingView({ final: true, remainingMs: 9_000 })} />, { rt }))

  expect(vibrate).toHaveBeenCalledTimes(1)
  expect(screen.getByText('Biri bitirdi, son saniyeler!')).toBeInTheDocument()
})

it('fills fields from the server draft but never overwrites the focused field', async () => {
  const { rerender, rt } = await show()
  const user = setup()
  await user.type(field('İsim'), 'Ka')

  rerender(renderWith(<IsimSehirWriting view={writingView({ mine: { isim: 'K', sehir: 'Konya' } })} />, { rt }))

  expect(field('İsim')).toHaveValue('Ka')
  expect(field('Şehir')).toHaveValue('Konya')
})

it('shows how far everyone is', async () => {
  await show()
  expect(screen.getByText(`${host.username} 2/3`)).toBeInTheDocument()
  expect(screen.getByText(`${ayse.username} 3/3`)).toBeInTheDocument()
})

it('a spectator sees progress but no fields', async () => {
  render(renderWith(<IsimSehirWriting view={writingView({ isPlayer: false })} />, { rt: fakeRealtime() }))

  expect(await screen.findByText('Bu turu izliyorsun.')).toBeInTheDocument()
  expect(screen.queryByRole('textbox')).not.toBeInTheDocument()
  expect(screen.queryByRole('button', { name: 'Bitti!' })).not.toBeInTheDocument()
})

it('keeps what the server has not confirmed, and sends it again once reconnected', async () => {
  const invoke = vi.fn().mockRejectedValue(new Error('Bağlantı yok'))
  const offline = fakeRealtime({ invoke, status: 'reconnecting' })
  const { rerender } = await show(writingView(), offline)
  const user = setup()

  await user.type(field('Şehir'), 'Kars')
  await act(() => vi.advanceTimersByTimeAsync(300)) // the send fails
  await user.click(field('İsim'))
  rerender(renderWith(<IsimSehirWriting view={writingView({ mine: {} })} />, { rt: offline }))
  expect(field('Şehir')).toHaveValue('Kars')

  invoke.mockReset()
  invoke.mockResolvedValue('ok')
  rerender(renderWith(<IsimSehirWriting view={writingView({ mine: {} })} />, { rt: fakeRealtime({ invoke, status: 'connected' }) }))

  await vi.waitFor(() => expect(invoke).toHaveBeenCalledWith('GameAction', 'answer', { round: 2, category: 'sehir', text: 'Kars' }))
})

it('a field just left does not flick back while its answer is on the way', async () => {
  const invoke = vi.fn(() => new Promise(() => {})) // never answers
  const rt = fakeRealtime({ invoke: invoke as never })
  const { rerender } = await show(writingView(), rt)
  const user = setup()

  await user.type(field('Ülke'), 'Kenya')
  await user.click(field('İsim')) // blur sends at once

  rerender(renderWith(<IsimSehirWriting view={writingView({ mine: { isim: 'K' } })} />, { rt }))
  expect(field('Ülke')).toHaveValue('Kenya')
})

it('in the final seconds every keystroke is sent at once', async () => {
  const { rt } = await show(writingView({ final: true, remainingMs: 8_000 }))

  await setup().type(field('İsim'), 'Kaan')

  expect(answerCalls(rt).at(-1)).toEqual(['GameAction', 'answer', { round: 2, category: 'isim', text: 'Kaan' }])
})
