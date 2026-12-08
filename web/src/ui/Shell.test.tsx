import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, expect, it, vi } from 'vitest'
import { fakeRealtime, renderWith, user } from '../test/fakes'
import { Shell } from './Shell'

afterEach(() => vi.unstubAllGlobals())
const stubMe = () => vi.stubGlobal('fetch', vi.fn(async () => Response.json(user('ali', 4821))))

it('shows a back button off the home page that returns home when there is no history', async () => {
  stubMe()
  render(renderWith(<Shell>profil</Shell>, { rt: fakeRealtime(), path: '/profil', route: '/profil' }))

  await userEvent.click(screen.getByRole('button', { name: 'Geri' }))

  expect(screen.getByText('başka sayfa')).toBeInTheDocument()
})

it('has no back button on the home page', () => {
  stubMe()
  render(renderWith(<Shell>ana</Shell>, { rt: fakeRealtime() }))
  expect(screen.queryByRole('button', { name: 'Geri' })).not.toBeInTheDocument()
})
