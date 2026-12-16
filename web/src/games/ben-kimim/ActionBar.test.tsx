import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { fakeRealtime, renderWith } from '../../test/fakes'
import { BkTable } from './BkTable'
import { me, myTurnView } from './fixtures'

vi.mock('./sound', () => ({ prime: vi.fn(), tension: vi.fn(), win: vi.fn(), lose: vi.fn() }))

beforeEach(() => vi.stubGlobal('fetch', vi.fn(async () => Response.json({ token: 't', user: me }))))
afterEach(() => vi.unstubAllGlobals())

async function show() {
  // Never answers, as if the server were slow: a second tap must not send again.
  const rt = fakeRealtime({ invoke: vi.fn(() => new Promise(() => {})) as never })
  render(renderWith(<BkTable view={myTurnView()} />, { rt }))
  await screen.findByRole('button', { name: 'Atla' })
  return rt
}
const sent = (rt: ReturnType<typeof fakeRealtime>, action: string) =>
  vi.mocked(rt.invoke).mock.calls.filter((c) => c[0] === 'GameAction' && c[1] === action)

it('skip sends once, however fast the taps', async () => {
  const rt = await show()
  const skip = screen.getByRole('button', { name: 'Atla' })
  await userEvent.click(skip)
  await userEvent.click(skip)
  expect(sent(rt, 'skip')).toEqual([['GameAction', 'skip', { hand: 1, turn: 2 }]])
})

it('guess: pick a person, confirm, sent once', async () => {
  const rt = await show()
  await userEvent.click(screen.getByRole('button', { name: 'Tahmin et' }))
  expect(screen.getByText('Kim olduğunu düşünüyorsan ona dokun')).toBeInTheDocument()
  await userEvent.click(screen.getByRole('button', { name: 'Zeynep' }))
  expect(sent(rt, 'flip')).toEqual([])

  const sheet = within(screen.getByRole('dialog', { name: 'Tahminin' }))
  expect(sheet.getByText('Zeynep olduğunu tahmin ediyorsun. Yanlışsa bu elden elenirsin.')).toBeInTheDocument()
  await userEvent.click(sheet.getByRole('button', { name: 'Tahmin et' }))
  await userEvent.click(sheet.getByRole('button', { name: 'Tahmin et' }))
  expect(sent(rt, 'guess')).toEqual([['GameAction', 'guess', { hand: 1, turn: 2, avatar: 'b01' }]])
})

it('cancel: nothing sent, the board goes back to flipping', async () => {
  const rt = await show()
  await userEvent.click(screen.getByRole('button', { name: 'Tahmin et' }))
  await userEvent.click(screen.getByRole('button', { name: 'Vazgeç' }))
  expect(screen.queryByText('Kim olduğunu düşünüyorsan ona dokun')).not.toBeInTheDocument()
  await userEvent.click(screen.getByRole('button', { name: 'Zeynep' }))
  expect(sent(rt, 'flip')).toHaveLength(1)
  expect(sent(rt, 'guess')).toEqual([])
})

it('cancel in the sheet sends nothing', async () => {
  const rt = await show()
  await userEvent.click(screen.getByRole('button', { name: 'Tahmin et' }))
  await userEvent.click(screen.getByRole('button', { name: 'Mehmet' }))
  await userEvent.click(within(screen.getByRole('dialog', { name: 'Tahminin' })).getByRole('button', { name: 'Vazgeç' }))
  expect(screen.queryByRole('dialog')).not.toBeInTheDocument()
  expect(sent(rt, 'guess')).toEqual([])
})
