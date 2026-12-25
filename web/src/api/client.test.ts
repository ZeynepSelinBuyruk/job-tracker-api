import { beforeEach, expect, test, vi } from 'vitest'
import { api, signIn, signOut } from './client'
import { clearSession, getAccessToken, getRefreshToken, saveSession } from './session'

type Handler = (path: string, init: RequestInit) => Response

const json = (body: unknown, status = 200) => new Response(JSON.stringify(body), { status })
const bearer = (init: RequestInit) => (init.headers as Record<string, string>)['Authorization']

function mockApi(handler: Handler) {
  const mock = vi.fn(async (path: string, init: RequestInit) => handler(path, init))
  vi.stubGlobal('fetch', mock)
  return mock
}

/** An API that accepts only "new" as access token and swaps the refresh token "r1" for it. */
const apiWithExpiredToken: Handler = (path, init) => {
  if (path === '/api/auth/refresh') return json({ accessToken: 'new', refreshToken: 'r2' })
  return bearer(init) === 'Bearer new' ? json('ok') : json({}, 401)
}

beforeEach(() => {
  clearSession()

  // jsdom has no Web Locks. This stand-in runs the callbacks one after another, like the real one.
  let queue: Promise<unknown> = Promise.resolve()
  const request = (_name: string, work: () => Promise<unknown>) => {
    const result = queue.then(work)
    queue = result.catch(() => undefined)
    return result
  }
  vi.stubGlobal('navigator', { locks: { request } })
})

test('an expired access token is renewed and the request is sent again', async () => {
  saveSession({ accessToken: 'old', refreshToken: 'r1' })
  mockApi(apiWithExpiredToken)

  expect(await api('GET', '/api/statistics')).toBe('ok')
  expect(getRefreshToken()).toBe('r2')
})

test('requests that fail together use the refresh token only once', async () => {
  saveSession({ accessToken: 'old', refreshToken: 'r1' })
  const fetch = mockApi(apiWithExpiredToken)

  await Promise.all([api('GET', '/api/statistics'), api('GET', '/api/applications')])

  expect(fetch.mock.calls.filter(([path]) => path === '/api/auth/refresh')).toHaveLength(1)
})

test('a rejected refresh token signs the user out', async () => {
  saveSession({ accessToken: 'old', refreshToken: 'r1' })
  mockApi(() => json({ title: 'The refresh token is not valid.' }, 401))

  await expect(api('GET', '/api/statistics')).rejects.toThrow('The refresh token is not valid.')
  expect(getRefreshToken()).toBeNull()
})

test('a server error while renewing keeps the user signed in', async () => {
  saveSession({ accessToken: 'old', refreshToken: 'r1' })
  mockApi((path) => json({}, path === '/api/auth/refresh' ? 503 : 401))

  await expect(api('GET', '/api/statistics')).rejects.toThrow('Something went wrong')
  expect(getRefreshToken()).toBe('r1')
})

test('signing out clears the session even when the server cannot be reached', async () => {
  saveSession({ accessToken: 'a', refreshToken: 'r1' })
  mockApi(() => {
    throw new TypeError('Failed to fetch')
  })

  await signOut()

  expect(getAccessToken()).toBeNull()
  expect(getRefreshToken()).toBeNull()
})

test('validation messages from the API reach the user', async () => {
  mockApi(() => json({ title: 'Invalid', errors: { Email: ['Taken.'], Password: ['Too short.'] } }, 400))

  await expect(signIn('a@example.com', 'x')).rejects.toThrow('Taken. Too short.')
})
