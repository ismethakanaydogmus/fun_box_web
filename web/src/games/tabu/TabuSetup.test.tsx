import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, expect, it, vi } from 'vitest'
import { fakeRealtime, renderWith } from '../../test/fakes'
import { ayse, me, setupView } from './fixtures'
import { TabuSetup } from './TabuSetup'

beforeEach(() => vi.stubGlobal('fetch', vi.fn(async () => Response.json(me))))
afterEach(() => vi.unstubAllGlobals())

const team = (name: string) => screen.getByRole('region', { name })

it('shows teams and lets me join one', async () => {
  const rt = fakeRealtime()
  render(renderWith(<TabuSetup view={setupView()} />, { rt }))

  expect(within(team('Takım 2')).getByText('ayse')).toBeInTheDocument()
  expect(within(screen.getByRole('region', { name: 'Takım seçmeyenler' })).getByText('ali')).toBeInTheDocument()
  await userEvent.click(within(team('Takım 2')).getByRole('button', { name: 'Bu takıma geç' }))

  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'joinTeam', { team: 1 })
})

it('host can randomize and start', async () => {
  const rt = fakeRealtime()
  render(renderWith(<TabuSetup view={setupView({ isHost: true })} />, { rt }))

  await userEvent.click(screen.getByRole('button', { name: 'Rastgele dağıt' }))
  await userEvent.click(screen.getByRole('button', { name: 'Oyunu başlat' }))

  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'randomize', {})
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'begin', {})
})

it('host edits settings', async () => {
  const rt = fakeRealtime()
  render(renderWith(<TabuSetup view={setupView({ isHost: true })} />, { rt }))

  await userEvent.click(screen.getByRole('button', { name: 'Ayarlar' }))
  const sheet = screen.getByRole('dialog', { name: 'Ayarlar' })
  await userEvent.click(within(sheet).getByRole('button', { name: '90 sn' }))
  await userEvent.click(within(sheet).getByRole('button', { name: 'Tur sayısı' }))
  await userEvent.click(within(sheet).getByRole('button', { name: 'Pas hakkını azalt' }))
  await userEvent.click(within(sheet).getByRole('button', { name: 'Kaydet' }))

  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'settings', { turnSeconds: 90, passes: 2, goal: 'rounds', target: 5 })
})

it('host renames a team, picks a free color and moves a player', async () => {
  const rt = fakeRealtime()
  render(renderWith(<TabuSetup view={setupView({ isHost: true })} />, { rt }))

  await userEvent.click(within(team('Takım 1')).getByRole('button', { name: 'Takımı düzenle' }))
  const sheet = screen.getByRole('dialog', { name: 'Takım 1' })
  expect(within(sheet).getByRole('button', { name: 'Yeşil' })).toBeDisabled()
  await userEvent.click(within(sheet).getByRole('button', { name: 'Mavi' }))
  await userEvent.clear(within(sheet).getByLabelText('Takım adı'))
  await userEvent.type(within(sheet).getByLabelText('Takım adı'), 'Kartallar')
  await userEvent.click(within(sheet).getByRole('button', { name: 'Adı kaydet' }))
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'colorTeam', { team: 0, color: 'sea' })
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'renameTeam', { team: 0, name: 'Kartallar' })

  await userEvent.click(within(team('Takım 2')).getByRole('button', { name: 'ayse' }))
  await userEvent.click(within(screen.getByRole('dialog', { name: 'ayse' })).getByRole('button', { name: 'Takım 1' }))
  expect(rt.invoke).toHaveBeenCalledWith('GameAction', 'moveTeam', { user: ayse.id, team: 0 })
})

it('non-host sees no host controls', () => {
  render(renderWith(<TabuSetup view={setupView()} />, { rt: fakeRealtime() }))

  expect(screen.queryByRole('button', { name: 'Rastgele dağıt' })).not.toBeInTheDocument()
  expect(screen.queryByRole('button', { name: 'Ayarlar' })).not.toBeInTheDocument()
  expect(screen.queryByRole('button', { name: 'Takımı düzenle' })).not.toBeInTheDocument()
  expect(screen.queryByRole('button', { name: 'ayse' })).not.toBeInTheDocument()
  expect(screen.getByText('Tur 60 sn, 3 pas, 30 puana kadar')).toBeInTheDocument()
  expect(screen.getByText('Oda sahibi başlatınca oyun başlar.')).toBeInTheDocument()
})
