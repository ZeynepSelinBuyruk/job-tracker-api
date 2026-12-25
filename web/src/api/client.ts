import { clearSession, getAccessToken, getRefreshToken, saveSession } from './session'
import type { Tokens } from './types'

export class ApiError extends Error {
  readonly status: number

  constructor(status: number, message: string) {
    super(message)
    this.status = status
  }
}

type Method = 'GET' | 'POST' | 'PUT' | 'PATCH' | 'DELETE'

/** Calls the API as the signed-in user, renewing the access token when it has expired. */
export async function api<T>(method: Method, path: string, body?: unknown): Promise<T> {
  let token = getAccessToken() ?? (await renewAccessToken(null))
  let response = await send(method, path, body, token)

  if (response.status === 401) {
    token = await renewAccessToken(token)
    response = await send(method, path, body, token)
  }

  return read<T>(response)
}

export async function signIn(email: string, password: string) {
  saveSession(await read<Tokens>(await send('POST', '/api/auth/login', { email, password })))
}

export async function register(email: string, password: string) {
  saveSession(await read<Tokens>(await send('POST', '/api/auth/register', { email, password })))
}

export async function startDemo() {
  saveSession(await read<Tokens>(await send('POST', '/api/auth/demo')))
}

export async function signOut() {
  const refreshToken = getRefreshToken()
  clearSession()
  if (refreshToken) {
    // The user is signed out here either way. This also ends the session on the server.
    await send('POST', '/api/auth/logout', { refreshToken }).catch(() => undefined)
  }
}

/**
 * A refresh token works once, and using it twice ends every session. The lock makes requests
 * and tabs take turns, so each one either uses the newest token or finds the work already done.
 */
function renewAccessToken(expired: string | null): Promise<string> {
  return navigator.locks.request('job-tracker.refresh', async () => {
    const current = getAccessToken()
    if (current && current !== expired) return current

    const refreshToken = getRefreshToken()
    if (!refreshToken) throw new ApiError(401, 'Please sign in again.')

    const response = await send('POST', '/api/auth/refresh', { refreshToken })
    if (response.status === 401) clearSession()

    const tokens = await read<Tokens>(response)
    saveSession(tokens)
    return tokens.accessToken
  })
}

async function send(method: Method, path: string, body?: unknown, token?: string) {
  const headers: Record<string, string> = {}
  if (body !== undefined) headers['Content-Type'] = 'application/json'
  if (token) headers['Authorization'] = `Bearer ${token}`

  try {
    return await fetch(path, { method, headers, body: JSON.stringify(body) })
  } catch {
    throw new ApiError(0, 'Could not reach the server. Check your connection and try again.')
  }
}

async function read<T>(response: Response): Promise<T> {
  if (!response.ok) throw new ApiError(response.status, await describeError(response))
  return (response.status === 204 ? undefined : await response.json()) as T
}

async function describeError(response: Response) {
  if (response.status === 429) return 'Too many attempts. Wait a minute and try again.'

  // ASP.NET Core sends { title, errors: { Field: ["message"] } }.
  const problem = await response.json().catch(() => null)
  const messages = Object.values<string[]>(problem?.errors ?? {}).flat()
  return messages.join(' ') || problem?.title || 'Something went wrong. Please try again.'
}
