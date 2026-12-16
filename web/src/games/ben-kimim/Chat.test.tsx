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

it('no chat when it is off', () => {
  render(renderWith(<Chat chat={null} players={players} meId={me.id} />, { rt: fakeRealtime() }))
  expect(screen.queryByRole('button', { name: /Sohbet/ })).not.toBeInTheDocument()
})

it('counts new messages until I open it', async () => {
  const rt = fakeRealtime()
  const { rerender } = render(renderWith(<Chat chat={[]} players={players} meId={me.id} />, { rt }))
  expect(screen.getByRole('button', { name: 'Sohbet' })).toBeInTheDocument()
  rerender(renderWith(<Chat chat={[{ id: 1, user: ayse.id, text: 'kadın mı?' }]} players={players} meId={me.id} />, { rt }))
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
  render(renderWith(<Chat chat={[]} players={players} meId={me.id} />, { rt }))
  await userEvent.click(screen.getByRole('button', { name: 'Sohbet' }))
  const box = screen.getByRole('textbox', { name: 'Mesaj' })
  expect(box).toHaveAttribute('maxLength', '120')
  await userEvent.type(box, 'evet{Enter}')
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'chat', { text: 'evet' })
})
