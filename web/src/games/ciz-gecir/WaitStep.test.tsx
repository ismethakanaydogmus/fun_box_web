import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { fakeRealtime, renderWith } from '../../test/fakes'
import { ayse, me, playingView, task } from './fixtures'
import { WaitStep } from './WaitStep'

beforeEach(() => vi.stubGlobal('fetch', vi.fn(async () => Response.json({ token: 't', user: me }))))
afterEach(() => vi.unstubAllGlobals())

it('shows who is done and reopens the work', async () => {
  const rt = fakeRealtime()
  const view = playingView({ step: 1, kind: 'draw', done: [me.id, ayse.id], task: task({ kind: 'draw', submitted: true }) })
  render(renderWith(<WaitStep view={view} />, { rt }))
  expect(screen.getByRole('heading', { name: 'Bitti! Diğerleri bekleniyor' })).toBeInTheDocument()
  expect(screen.getByText('2/3 hazır')).toBeInTheDocument()
  await userEvent.click(screen.getByRole('button', { name: 'Düzenle' }))
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'edit', { step: 1 })
})

it('the host can end an untimed step', async () => {
  const rt = fakeRealtime()
  const view = playingView({ isHost: true, remainingMs: null, settings: { pace: 'suresiz', length: 'tam' }, task: task({ submitted: true }) })
  render(renderWith(<WaitStep view={view} />, { rt }))
  expect(screen.getByRole('timer')).toHaveTextContent('Süresiz')
  await userEvent.click(screen.getByRole('button', { name: 'Turu bitir' }))
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'endStep', { step: 0 })
})

it('once time is up there is nothing left to edit', () => {
  const view = playingView({ remainingMs: 0, done: [me.id], task: task({ submitted: true }) })
  render(renderWith(<WaitStep view={view} />, { rt: fakeRealtime() }))
  expect(screen.queryByRole('button', { name: 'Düzenle' })).not.toBeInTheDocument()
  expect(screen.getByText('Süre doldu, adım kapanıyor.')).toBeInTheDocument()
})
