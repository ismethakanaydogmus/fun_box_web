import { apiFetch, json } from './api'
import type { FriendsResponse } from './types'

export type SendResult = 'Sent' | 'BecameFriends' | 'AlreadyFriends' | 'AlreadyPending'

export const sendResultText: Record<SendResult, string> = {
  Sent: 'İstek gönderildi',
  BecameFriends: 'Artık arkadaşsınız',
  AlreadyFriends: 'Zaten arkadaşsınız',
  AlreadyPending: 'İstek zaten bekliyor',
}

export const fetchFriends = () => apiFetch<FriendsResponse>('/api/friends')

export async function sendFriendRequest(target: { username: string; tag: number } | { userId: string }): Promise<string> {
  const { result } = await apiFetch<{ result: SendResult }>('/api/friends/requests', { method: 'POST', ...json(target) })
  return sendResultText[result]
}
