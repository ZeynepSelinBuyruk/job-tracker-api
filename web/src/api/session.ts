import { useSyncExternalStore } from 'react'
import type { Tokens } from './types'

/**
 * The access token lives only in memory. The refresh token is kept in localStorage, so the
 * user stays signed in after a reload and in other tabs.
 */
const storageKey = 'job-tracker.refresh-token'
const listeners = new Set<() => void>()
let accessToken: string | null = null

export const getAccessToken = () => accessToken
export const getRefreshToken = () => localStorage.getItem(storageKey)

export function saveSession(tokens: Tokens) {
  accessToken = tokens.accessToken
  localStorage.setItem(storageKey, tokens.refreshToken)
  notify()
}

export function clearSession() {
  accessToken = null
  localStorage.removeItem(storageKey)
  notify()
}

export function useIsSignedIn() {
  return useSyncExternalStore(subscribe, () => getRefreshToken() !== null)
}

function notify() {
  listeners.forEach((listener) => listener())
}

function subscribe(listener: () => void) {
  listeners.add(listener)
  window.addEventListener('storage', onOtherTabChange)
  return () => {
    listeners.delete(listener)
    if (listeners.size === 0) window.removeEventListener('storage', onOtherTabChange)
  }
}

/** Another tab signed out, or signed in as someone else: this tab's token is out of date. */
function onOtherTabChange(event: StorageEvent) {
  if (event.key !== storageKey && event.key !== null) return
  if (getRefreshToken() === null) accessToken = null
  notify()
}
