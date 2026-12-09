import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { fakeRealtime, renderWith } from '../../test/fakes'
import { ayse, can, host, me, votingView } from './fixtures'
import { MuhtemelVoting } from './MuhtemelVoting'

beforeEach(() => vi.stubGlobal('fetch', vi.fn(async () => Response.json({ token: 't', user: me }))))
afterEach(() => vi.unstubAllGlobals())

const voteCalls = (rt: ReturnType<typeof fakeRealtime>) =>
  (rt.invoke as ReturnType<typeof vi.fn>).mock.calls.filter((c) => c[1] === 'vote')

async function show(view = votingView(), rt = fakeRealtime()) {
  const r = render(renderWith(<MuhtemelVoting view={view} />, { rt }))
  await screen.findByRole('button', { name: /ali/ })
  return { rt, ...r }
}

it('shows the question, a countdown and one button per player, mine marked', async () => {
  await show()
  expect(screen.getByRole('heading', { name: 'Kim tatile gidip pasaportunu otelde unutur?' })).toBeInTheDocument()
  expect(screen.getByLabelText('Kalan süre')).toHaveTextContent('10')
  for (const u of [host, ayse, can]) expect(screen.getByRole('button', { name: u.username })).toHaveAttribute('aria-pressed', 'false')
  expect(screen.getByRole('button', { name: 'ali (sen)' })).toBeInTheDocument()
})

it('tapping a player sends the vote at once and marks it chosen', async () => {
  const { rt } = await show()
  await userEvent.click(screen.getByRole('button', { name: 'ayse' }))

  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'vote', { round: 1, target: ayse.id })
  expect(screen.getByRole('button', { name: 'ayse' })).toHaveAttribute('aria-pressed', 'true')
  await userEvent.click(screen.getByRole('button', { name: 'ayse' }))
  expect(voteCalls(rt)).toHaveLength(1)
})

it('a vote for yourself is allowed', async () => {
  const { rt } = await show()
  await userEvent.click(screen.getByRole('button', { name: 'ali (sen)' }))
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'vote', { round: 1, target: me.id })
})

it('follows the server: my vote from the server is shown as chosen', async () => {
  await show(votingView({ myVote: can.id }))
  expect(screen.getByRole('button', { name: 'can' })).toHaveAttribute('aria-pressed', 'true')
})

it('vibrates on vote', async () => {
  const vibrate = vi.fn()
  Object.defineProperty(navigator, 'vibrate', { value: vibrate, configurable: true })
  await show()
  await userEvent.click(screen.getByRole('button', { name: 'can' }))
  expect(vibrate).toHaveBeenCalledTimes(1)
})

it('shows how many voted, never whom', async () => {
  await show(votingView({ voted: [host.id, ayse.id] }))
  expect(screen.getByText('2/4 oy verdi')).toBeInTheDocument()
  expect(screen.getByRole('button', { name: 'ayse' })).toHaveAttribute('aria-pressed', 'false')
})

it('the bar turns red in the last 3 seconds', async () => {
  await show(votingView({ remainingMs: 2_000 }))
  expect(screen.getByTestId('countdown-bar').className).toContain('bg-brick')
})

it('the bar is not red with time left', async () => {
  await show()
  expect(screen.getByTestId('countdown-bar').className).not.toContain('bg-brick')
})

it('a spectator sees the question without buttons', async () => {
  render(renderWith(<MuhtemelVoting view={votingView({ isPlayer: false })} />, { rt: fakeRealtime() }))
  expect(await screen.findByText('Bu soruyu izliyorsun.')).toBeInTheDocument()
  expect(screen.queryByRole('button', { name: 'ayse' })).not.toBeInTheDocument()
})

it('a spectator also sees how many voted', async () => {
  render(renderWith(<MuhtemelVoting view={votingView({ isPlayer: false, voted: [host.id, ayse.id] })} />, { rt: fakeRealtime() }))
  expect(await screen.findByText('2/4 oy verdi')).toBeInTheDocument()
})

it('a refused vote rolls back to the server vote', async () => {
  const rt = fakeRealtime({ invoke: vi.fn().mockResolvedValue('Süre doldu.') as ReturnType<typeof fakeRealtime>['invoke'] })
  await show(votingView({ myVote: can.id }), rt)
  await userEvent.click(screen.getByRole('button', { name: 'ayse' }))

  expect(await screen.findByRole('button', { name: 'can' })).toHaveAttribute('aria-pressed', 'true')
  expect(screen.getByRole('button', { name: 'ayse' })).toHaveAttribute('aria-pressed', 'false')
})

it('a new question clears my pick', async () => {
  const rt = fakeRealtime()
  const { rerender } = await show(votingView(), rt)
  await userEvent.click(screen.getByRole('button', { name: 'ayse' }))
  rerender(renderWith(<MuhtemelVoting view={votingView({ round: 2 })} />, { rt }))
  expect(screen.getByRole('button', { name: 'ayse' })).toHaveAttribute('aria-pressed', 'false')
})

it('when the countdown hits zero the buttons stop taking votes', async () => {
  const rt = fakeRealtime()
  await show(votingView({ remainingMs: 0 }), rt)
  expect(screen.getByRole('button', { name: 'ayse' })).toBeDisabled()
  await userEvent.click(screen.getByRole('button', { name: 'ayse' }))
  expect(voteCalls(rt)).toHaveLength(0)
})
