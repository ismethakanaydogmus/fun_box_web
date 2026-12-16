import { render, screen } from '@testing-library/react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { fakeRealtime, renderWith, roomView } from '../../test/fakes'
import { BenKimim } from './BenKimim'
import { ali, ayse, finishedView, handOverView, me, playingView, setupView } from './fixtures'
import type { BkView } from './types'

vi.mock('./sound', () => ({ prime: vi.fn(), tension: vi.fn(), win: vi.fn(), lose: vi.fn() }))

beforeEach(() => vi.stubGlobal('fetch', vi.fn(async () => Response.json({ token: 't', user: me }))))
afterEach(() => vi.unstubAllGlobals())

const room = (game: BkView) => ({
  ...roomView('ABCD', [{ u: me, host: true }, { u: ayse }, { u: ali }]),
  phase: 'playing' as const,
  selectedGame: 'ben-kimim',
  game,
})
const show = (game: BkView) => render(renderWith(<BenKimim room={room(game)} />, { rt: fakeRealtime() }))

it('setup', () => {
  show(setupView())
  expect(screen.getByText('Kaç el?')).toBeInTheDocument()
})

it('playing, with the chat button', async () => {
  show(playingView())
  expect(await screen.findByRole('list', { name: 'Kafalar' })).toBeInTheDocument()
  expect(screen.getByRole('button', { name: 'Sohbet' })).toBeInTheDocument()
})

it('hand over', () => {
  show(handOverView())
  expect(screen.getByRole('button', { name: 'Sonraki el' })).toBeInTheDocument()
})

it('finished', () => {
  show(finishedView())
  expect(screen.getByRole('heading', { name: 'ali kazandı!' })).toBeInTheDocument()
})

it('no chat button when the chat is off', () => {
  show(playingView({ chat: null }))
  expect(screen.queryByRole('button', { name: /Sohbet/ })).not.toBeInTheDocument()
})
