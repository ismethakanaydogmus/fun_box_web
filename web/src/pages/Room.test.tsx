import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { fakeRealtime, renderWith, roomView, user } from '../test/fakes'
import { setupView } from '../games/tombala/fixtures'
import Room from './Room'

const me = user('ali', 4821)
const host = user('veli', 1234)

beforeEach(() => {
  vi.stubGlobal(
    'fetch',
    vi.fn(async (url: string) =>
      url.endsWith('/api/auth/refresh') ? Response.json({ token: 't', user: me }) : Response.json({ friends: [], incoming: [], outgoing: [] }),
    ),
  )
})
afterEach(() => vi.unstubAllGlobals())

describe('Room', () => {
  it('joins the room and lists players with the host badge', async () => {
    const rt = fakeRealtime({ room: roomView('48213907', [{ u: host, host: true }, { u: me }]) })
    render(renderWith(<Room />, { rt, path: '/oda/48213907', route: '/oda/:code' }))

    const list = await screen.findByRole('list', { name: 'Oyuncular' })
    const items = within(list).getAllByRole('listitem')
    expect(items).toHaveLength(2)
    expect(within(items[0]).getByText('veli')).toBeInTheDocument()
    expect(within(items[0]).getByText('Oda sahibi')).toBeInTheDocument()
    expect(within(items[1]).queryByText('Oda sahibi')).not.toBeInTheDocument()
    expect(rt.invoke).toHaveBeenCalledWith('JoinRoom', '48213907')
  })

  it('shows a message when the room does not exist', async () => {
    const rt = fakeRealtime({ invoke: vi.fn().mockResolvedValue('notFound') })
    render(renderWith(<Room />, { rt, path: '/oda/11111111', route: '/oda/:code' }))

    expect(await screen.findByText('Oda bulunamadı')).toBeInTheDocument()
  })

  it('shows a message when the room is full', async () => {
    const rt = fakeRealtime({ invoke: vi.fn().mockResolvedValue('full') })
    render(renderWith(<Room />, { rt, path: '/oda/11111111', route: '/oda/:code' }))

    expect(await screen.findByText('Oda dolu')).toBeInTheDocument()
  })

  it('asks to wait after too many join attempts', async () => {
    const rt = fakeRealtime({ invoke: vi.fn().mockResolvedValue('tooMany') })
    render(renderWith(<Room />, { rt, path: '/oda/11111111', route: '/oda/:code' }))

    expect(await screen.findByText('Çok fazla deneme')).toBeInTheDocument()
  })

  it('lets the host start the selected game and shows a refusal', async () => {
    const invoke = vi.fn(async (method: string) => (method === 'StartGame' ? 'En az 2 oyuncu gerekli.' : 'ok'))
    const view = { ...roomView('48213907', [{ u: me, host: true }]), selectedGame: 'tombala' }
    const rt = fakeRealtime({ room: view, invoke: invoke as never })
    render(renderWith(<Room />, { rt, path: '/oda/48213907', route: '/oda/:code' }))

    await userEvent.click(await screen.findByRole('button', { name: 'Oyunu başlat' }))

    expect(invoke).toHaveBeenCalledWith('StartGame')
    expect(await screen.findByText('En az 2 oyuncu gerekli.')).toBeInTheDocument()
  })

  it('shows the game instead of the lobby while playing', async () => {
    const view = { ...roomView('48213907', [{ u: me, host: true }]), selectedGame: 'tombala', phase: 'playing' as const, game: setupView() }
    render(renderWith(<Room />, { rt: fakeRealtime({ room: view }), path: '/oda/48213907', route: '/oda/:code' }))

    expect(await screen.findByRole('button', { name: 'Kart al' })).toBeInTheDocument()
    expect(screen.queryByRole('heading', { name: 'Oyun' })).not.toBeInTheDocument()
  })

  it('lets a player leave the room during a game', async () => {
    const view = {
      ...roomView('48213907', [{ u: host, host: true }, { u: me }]),
      selectedGame: 'tombala',
      phase: 'playing' as const,
      game: setupView({ isHost: false }),
    }
    const rt = fakeRealtime({ room: view })
    render(renderWith(<Room />, { rt, path: '/oda/48213907', route: '/oda/:code' }))

    await userEvent.click(await screen.findByRole('button', { name: 'Odadan çık' }))

    expect(rt.invoke).toHaveBeenCalledWith('LeaveRoom')
    expect(screen.queryByRole('button', { name: 'Oyunu bitir' })).not.toBeInTheDocument()
  })

  it('lets the host end the game before the drawing starts', async () => {
    const view = { ...roomView('48213907', [{ u: me, host: true }]), selectedGame: 'tombala', phase: 'playing' as const, game: setupView() }
    const rt = fakeRealtime({ room: view })
    render(renderWith(<Room />, { rt, path: '/oda/48213907', route: '/oda/:code' }))

    await userEvent.click(await screen.findByRole('button', { name: 'Oyunu bitir' }))
    await userEvent.click(screen.getByRole('button', { name: 'Evet, bitir' }))

    expect(rt.invoke).toHaveBeenCalledWith('EndGame')
  })

  it('offers Tabu as a playable game', async () => {
    const rt = fakeRealtime({ room: roomView('48213907', [{ u: me, host: true }]) })
    render(renderWith(<Room />, { rt, path: '/oda/48213907', route: '/oda/:code' }))

    await userEvent.click(await screen.findByRole('button', { name: /Tabu/ }))

    expect(screen.queryByText('Yakında')).not.toBeInTheDocument()
    expect(rt.invoke).toHaveBeenCalledWith('SelectGame', 'tabu')
  })
  it('offers İsim Şehir as a playable game', async () => {
    const rt = fakeRealtime({ room: roomView('48213907', [{ u: me, host: true }]) })
    render(renderWith(<Room />, { rt, path: '/oda/48213907', route: '/oda/:code' }))

    await userEvent.click(await screen.findByRole('button', { name: /İsim Şehir/ }))

    expect(screen.queryByText('Yakında')).not.toBeInTheDocument()
    expect(rt.invoke).toHaveBeenCalledWith('SelectGame', 'isim-sehir')
  })
  it('offers Kim Daha Muhtemel as a playable game', async () => {
    const rt = fakeRealtime({ room: roomView('48213907', [{ u: me, host: true }]) })
    render(renderWith(<Room />, { rt, path: '/oda/48213907', route: '/oda/:code' }))

    await userEvent.click(await screen.findByRole('button', { name: /Kim Daha Muhtemel/ }))

    expect(screen.queryByText('Yakında')).not.toBeInTheDocument()
    expect(rt.invoke).toHaveBeenCalledWith('SelectGame', 'kim-daha-muhtemel')
  })

  it('offers Karışık Kelimeler as a playable game', async () => {
    const rt = fakeRealtime({ room: roomView('48213907', [{ u: me, host: true }]) })
    render(renderWith(<Room />, { rt, path: '/oda/48213907', route: '/oda/:code' }))

    await userEvent.click(await screen.findByRole('button', { name: /Karışık Kelimeler/ }))

    expect(rt.invoke).toHaveBeenCalledWith('SelectGame', 'karisik-kelimeler')
  })

  it('offers Son Kart as a playable game', async () => {
    const rt = fakeRealtime({ room: roomView('48213907', [{ u: me, host: true }]) })
    render(renderWith(<Room />, { rt, path: '/oda/48213907', route: '/oda/:code' }))

    await userEvent.click(await screen.findByRole('button', { name: /Son Kart/ }))

    expect(rt.invoke).toHaveBeenCalledWith('SelectGame', 'son-kart')
  })

  it('shows how many can play each game', async () => {
    const rt = fakeRealtime({ room: roomView('48213907', [{ u: me, host: true }]) })
    render(renderWith(<Room />, { rt, path: '/oda/48213907', route: '/oda/:code' }))

    const counts: Record<string, string> = {
      Tabu: '4–20 kişi',
      Tombala: '2–20 kişi',
      'İsim Şehir': '2–20 kişi',
      'Kim Daha Muhtemel': '3–20 kişi',
      'Karışık Kelimeler': '2–20 kişi',
      'Son Kart': '2–10 kişi',
      'Çiz Geçir': '3–20 kişi',
      'Ben Kimim': '2–8 kişi',
    }
    for (const [name, count] of Object.entries(counts)) {
      const card = await screen.findByRole('button', { name: new RegExp(`^${name}`) })
      expect(within(card).getByRole('img', { name: count })).toBeInTheDocument()
    }
  })
})
