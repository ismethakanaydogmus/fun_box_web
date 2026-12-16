import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { fakeRealtime, renderWith } from '../../test/fakes'
import { Chat } from './Chat'
import { ali, ayse, me } from './fixtures'

beforeEach(() => {
  sessionStorage.clear()
  vi.stubGlobal('fetch', vi.fn(async () => Response.json({ token: 't', user: me })))
})
afterEach(() => vi.unstubAllGlobals())

const players = [me, ayse, ali]
const msgs = (n: number) => Array.from({ length: n }, (_, i) => ({ id: i + 1, user: ayse.id, text: `m${i + 1}` }))

it('no chat when it is off', () => {
  render(renderWith(<Chat chat={null} players={players} meId={me.id} room="ABCD" />, { rt: fakeRealtime() }))
  expect(screen.queryByRole('button', { name: /Sohbet/ })).not.toBeInTheDocument()
})

it('counts new messages until I open it', async () => {
  const rt = fakeRealtime()
  const { rerender } = render(renderWith(<Chat chat={[]} players={players} meId={me.id} room="ABCD" />, { rt }))
  expect(screen.getByRole('button', { name: 'Sohbet' })).toBeInTheDocument()
  rerender(renderWith(<Chat chat={[{ id: 1, user: ayse.id, text: 'kadın mı?' }]} players={players} meId={me.id} room="ABCD" />, { rt }))
  const button = screen.getByRole('button', { name: 'Sohbet, 1 okunmamış' })
  expect(within(button).getByText('1')).toBeInTheDocument()

  await userEvent.click(button)
  const log = screen.getByRole('log')
  expect(within(log).getByText('kadın mı?')).toBeInTheDocument()
  expect(within(log).getByText('ayse')).toBeInTheDocument()
  await userEvent.click(screen.getByRole('button', { name: 'Kapat' }))
  expect(screen.getByRole('button', { name: 'Sohbet' })).toBeInTheDocument()
})

it('sends what I write, up to 120 characters', async () => {
  const rt = fakeRealtime()
  render(renderWith(<Chat chat={[]} players={players} meId={me.id} room="ABCD" />, { rt }))
  await userEvent.click(screen.getByRole('button', { name: 'Sohbet' }))
  const box = screen.getByRole('textbox', { name: 'Mesaj' })
  expect(box).toHaveAttribute('maxLength', '120')
  await userEvent.type(box, 'evet{Enter}')
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'chat', { text: 'evet' })
})

it('a new game in the room counts its messages from the start', () => {
  sessionStorage.setItem('bk-chat-seen:ABCD', '5')
  const rt = fakeRealtime()
  const { rerender } = render(renderWith(<Chat chat={[]} players={players} meId={me.id} room="ABCD" />, { rt }))
  rerender(renderWith(<Chat chat={msgs(7)} players={players} meId={me.id} room="ABCD" />, { rt }))
  expect(screen.getByRole('button', { name: 'Sohbet, 7 okunmamış' })).toBeInTheDocument()
})

it('each room keeps its own mark', () => {
  sessionStorage.setItem('bk-chat-seen:XYZW', '2')
  render(renderWith(<Chat chat={msgs(2)} players={players} meId={me.id} room="ABCD" />, { rt: fakeRealtime() }))
  expect(screen.getByRole('button', { name: 'Sohbet, 2 okunmamış' })).toBeInTheDocument()
})
