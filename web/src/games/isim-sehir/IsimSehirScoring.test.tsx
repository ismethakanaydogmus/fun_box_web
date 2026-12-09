import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { fakeRealtime, renderWith } from '../../test/fakes'
import { board, host, me, scoringView } from './fixtures'
import { IsimSehirScoring } from './IsimSehirScoring'

beforeEach(() => vi.stubGlobal('fetch', vi.fn(async () => Response.json({ token: 't', user: me }))))
afterEach(() => vi.unstubAllGlobals())

async function show(view = scoringView(), rt = fakeRealtime()) {
  render(renderWith(<IsimSehirScoring view={view} />, { rt }))
  await screen.findByRole('radiogroup', { name: 'İsim puanı' })
  return rt
}

const mine = () => screen.getByRole('region', { name: 'Senin cevapların' })
const everyone = () => screen.getByRole('region', { name: 'Herkesin cevapları' })

it('my valid answers get 10/5/0, sent as I tap', async () => {
  const rt = await show()

  const group = within(mine()).getByRole('radiogroup', { name: 'İsim puanı' })
  await userEvent.click(within(group).getByRole('radio', { name: '5' }))

  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'score', { round: 2, category: 'isim', points: 5 })
  expect(within(group).getByRole('radio', { name: '5' })).toHaveAttribute('aria-checked', 'true')
})

it('an invalid answer is 0 and has no buttons', async () => {
  await show()

  expect(within(mine()).queryByRole('radiogroup', { name: 'Ülke puanı' })).not.toBeInTheDocument()
  expect(within(mine()).getByText('0 · puanlanamaz')).toBeInTheDocument()
})

it('marks words more than one player wrote', async () => {
  await show()
  expect(within(mine()).getByText('2 kişi yazdı')).toBeInTheDocument()
})

it("shows everyone's answers with the points they gave, or … if not yet", async () => {
  await show()

  const isim = within(everyone()).getByRole('region', { name: 'İsim' })
  expect(within(isim).getByText('Kerem')).toBeInTheDocument()
  expect(within(isim).getByLabelText(`${host.username} puanı`)).toHaveTextContent('5')
  const ulke = within(everyone()).getByRole('region', { name: 'Ülke' })
  expect(within(ulke).getByLabelText(`${host.username} puanı`)).toHaveTextContent('…')
})

it('finishing needs every valid answer scored, then sends finishScoring', async () => {
  const rt = await show()
  const finish = () => screen.getByRole('button', { name: /Puanlamayı bitir/ })
  expect(finish()).toBeDisabled()

  await userEvent.click(within(within(mine()).getByRole('radiogroup', { name: 'İsim puanı' })).getByRole('radio', { name: '10' }))
  await userEvent.click(within(within(mine()).getByRole('radiogroup', { name: 'Şehir puanı' })).getByRole('radio', { name: '5' }))

  expect(finish()).toHaveAccessibleName('Puanlamayı bitir (15)')
  await userEvent.click(finish())
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'finishScoring', { round: 2 })
})

it('after finishing the buttons lock and it waits for the others', async () => {
  await show(scoringView({ finished: [me.id] }))

  expect(screen.getByText('Diğerleri bekleniyor')).toBeInTheDocument()
  for (const r of within(mine()).getAllByRole('radio')) expect(r).toBeDisabled()
})

it('a spectator only sees everyone', async () => {
  render(renderWith(<IsimSehirScoring view={scoringView({ isPlayer: false, board: board() })} />, { rt: fakeRealtime() }))
  expect(await screen.findByRole('region', { name: 'Herkesin cevapları' })).toBeInTheDocument()
  expect(screen.queryByRole('region', { name: 'Senin cevapların' })).not.toBeInTheDocument()
})

it('scoring has no countdown', async () => {
  await show()
  expect(screen.queryByLabelText('Kalan süre')).not.toBeInTheDocument()
})
