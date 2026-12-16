import { HubConnectionBuilder, HubConnectionState, type HubConnection } from '@microsoft/signalr'
import { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState, type ReactNode } from 'react'
import { API_URL } from './api'
import { useAuth } from './auth'
import { quietLogger } from './signalrLogger'
import type { FriendStatus, InviteDto, RoomView } from './types'

export type RealtimeStatus = 'connecting' | 'connected' | 'reconnecting' | 'replaced' | 'offline'

export interface Realtime {
  status: RealtimeStatus
  /** The room this user is in, as the server last sent it. */
  room: RoomView | null
  /** Code of a room the server closed while we were in it. */
  closedRoom: string | null
  invites: InviteDto[]
  friendStatus: Record<string, FriendStatus>
  /** Bumps whenever friends or requests change; pages refetch on change. */
  friendsVersion: number
  invoke<T = unknown>(method: string, ...args: unknown[]): Promise<T>
  dismissInvite(id: string): void
  /** Reconnects after another device took over. */
  reconnect(): void
}

const BACKOFF = [0, 2000, 5000, 10000, 15000]

/** Delay before reconnect attempt `n`: quick at first, then every 30 s forever (phones sleep, trains go through tunnels). */
export const retryDelay = (n: number) => BACKOFF[n] ?? 30000

/** Broadcasts can overtake each other; keep only the newest state of a room. */
export const isNewerRoom = (prev: RoomView | null, next: RoomView) =>
  !prev || prev.code !== next.code || next.version > prev.version

export const RealtimeContext = createContext<Realtime | null>(null)

export function RealtimeProvider({ children }: { children: ReactNode }) {
  const { token } = useAuth()
  const [status, setStatus] = useState<RealtimeStatus>('offline')
  const [room, setRoom] = useState<RoomView | null>(null)
  const [closedRoom, setClosedRoom] = useState<string | null>(null)
  const [invites, setInvites] = useState<InviteDto[]>([])
  const [friendStatus, setFriendStatus] = useState<Record<string, FriendStatus>>({})
  const [friendsVersion, setFriendsVersion] = useState(0)
  const [generation, setGeneration] = useState(0)
  const conn = useRef<HubConnection | null>(null)
  const ready = useRef<Promise<void> | null>(null)
  const joinedCode = useRef<string | null>(null)

  useEffect(() => {
    if (!token) return
    let replaced = false
    // Leaving the page or a new token stops a connection that may still be starting; that is no error.
    let stopping = false
    const c = new HubConnectionBuilder()
      .withUrl(`${API_URL}/hubs/game`, { accessTokenFactory: () => token })
      .withAutomaticReconnect({ nextRetryDelayInMilliseconds: (ctx) => retryDelay(ctx.previousRetryCount) })
      .configureLogging(quietLogger(() => stopping))
      .build()
    const leaving = () => {
      stopping = true
    }
    window.addEventListener('pagehide', leaving)
    conn.current = c

    c.on('RoomState', (view: RoomView) => {
      joinedCode.current = view.code
      setRoom((r) => (isNewerRoom(r, view) ? view : r))
      setClosedRoom(null)
    })
    c.on('RoomClosed', (code: string) => {
      if (joinedCode.current === code) joinedCode.current = null
      setRoom((r) => (r?.code === code ? null : r))
      setClosedRoom(code)
    })
    c.on('Invited', (invite: InviteDto) => setInvites((list) => [...list.filter((i) => i.id !== invite.id), invite]))
    c.on('FriendStatus', (userId: string, s: FriendStatus) => setFriendStatus((m) => ({ ...m, [userId]: s })))
    c.on('FriendRequest', () => setFriendsVersion((v) => v + 1))
    c.on('FriendsChanged', () => setFriendsVersion((v) => v + 1))
    c.on('Replaced', () => {
      replaced = true
      setStatus('replaced')
      c.stop()
    })
    c.onreconnecting(() => setStatus('reconnecting'))
    c.onreconnected(async () => {
      setStatus('connected')
      if (joinedCode.current) await c.invoke('JoinRoom', joinedCode.current).catch(() => {})
    })
    c.onclose(() => !replaced && setStatus('offline'))

    // A dropped connection (e.g. the phone slept) comes back when the user returns or the network does.
    const revive = () => {
      if (!replaced && document.visibilityState === 'visible' && c.state === HubConnectionState.Disconnected)
        setGeneration((g) => g + 1)
    }
    document.addEventListener('visibilitychange', revive)
    window.addEventListener('online', revive)

    setStatus('connecting')
    ready.current = c.start().then(
      () => setStatus('connected'),
      () => setStatus('offline'),
    )
    return () => {
      document.removeEventListener('visibilitychange', revive)
      window.removeEventListener('online', revive)
      window.removeEventListener('pagehide', leaving)
      replaced = true
      stopping = true
      c.stop()
      conn.current = null
      setRoom(null)
      joinedCode.current = null
    }
  }, [token, generation])

  const invoke = useCallback(async <T,>(method: string, ...args: unknown[]): Promise<T> => {
    await ready.current
    const c = conn.current
    if (!c || c.state !== HubConnectionState.Connected) throw new Error('Bağlantı yok, birazdan tekrar dene.')
    if (method === 'LeaveRoom') {
      joinedCode.current = null
      setRoom(null)
    }
    return c.invoke<T>(method, ...args)
  }, [])

  const value = useMemo<Realtime>(
    () => ({
      status,
      room,
      closedRoom,
      invites,
      friendStatus,
      friendsVersion,
      invoke,
      dismissInvite: (id) => setInvites((list) => list.filter((i) => i.id !== id)),
      reconnect: () => setGeneration((g) => g + 1),
    }),
    [status, room, closedRoom, invites, friendStatus, friendsVersion, invoke],
  )

  return <RealtimeContext.Provider value={value}>{children}</RealtimeContext.Provider>
}

export function useRealtime(): Realtime {
  const ctx = useContext(RealtimeContext)
  if (!ctx) throw new Error('useRealtime must be used inside RealtimeProvider')
  return ctx
}
