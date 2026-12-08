// Mirrors api/FunBox.Api/Common/Dtos.cs
export type AvatarKind = 'none' | 'preset' | 'upload'
export interface AvatarDto {
  kind: AvatarKind
  value: string | null
}
export interface UserDto {
  id: string
  username: string
  tag: number
  avatar: AvatarDto
}
export interface AuthResponse {
  token: string
  user: UserDto
}
export type FriendStatus = 'offline' | 'online' | 'inRoom'
export interface FriendDto {
  user: UserDto
  status: FriendStatus
}
export interface FriendRequestDto {
  id: string
  from: UserDto
  to: UserDto
  createdAt: string
}
export interface FriendsResponse {
  friends: FriendDto[]
  incoming: FriendRequestDto[]
  outgoing: FriendRequestDto[]
}
export interface PlayerView {
  user: UserDto
  connected: boolean
  isHost: boolean
}
export interface RoomView {
  code: string
  players: PlayerView[]
  selectedGame: string | null
  phase: 'lobby' | 'playing' | 'finished'
  game: unknown
  /** Grows with every state the server sends for this room. */
  version: number
}
export interface InviteDto {
  id: string
  from: UserDto
  roomCode: string
  expiresAt: string
}
