import { render, screen } from '@testing-library/react'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import type { RoomView } from '../../lib/types'
import { fakeRealtime, renderWith, roomView } from '../../test/fakes'
import { CizGecir } from './CizGecir'
import { me, playingView, setupView, task } from './fixtures'
import type { CizView } from './types'

beforeEach(() => vi.stubGlobal('fetch', vi.fn(async () => Response.json({ token: 't', user: me }))))
afterEach(() => vi.unstubAllGlobals())

const room = (game: CizView): RoomView => ({ ...roomView('48213907', [{ u: me }]), selectedGame: 'ciz-gecir', phase: 'playing', game })
const show = (game: CizView) => render(renderWith(<CizGecir room={room(game)} />, { rt: fakeRealtime() }))

it('setup', () => {
  show(setupView())
  expect(screen.getByRole('heading', { name: 'Çiz Geçir' })).toBeInTheDocument()
})

it('a step to write, then waiting once done', () => {
  const { unmount } = show(playingView())
  expect(screen.getByRole('heading', { name: 'Bir cümle yaz' })).toBeInTheDocument()
  unmount()
  show(playingView({ task: task({ submitted: true }), done: [me.id] }))
  expect(screen.getByRole('heading', { name: 'Bitti! Diğerleri bekleniyor' })).toBeInTheDocument()
})

it('someone who came late watches', () => {
  show(playingView({ isPlayer: false, task: null }))
  expect(screen.getByText('Oyun sürüyor, albüm gösteriminde sen de izleyeceksin.')).toBeInTheDocument()
})
