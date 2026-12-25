import { useQueryClient } from '@tanstack/react-query'
import { useEffect } from 'react'
import { signOut } from './api/client'
import { useIsSignedIn } from './api/session'
import { ApplicationsPage } from './applications/ApplicationsPage'
import { AuthPage } from './auth/AuthPage'

export function App() {
  const isSignedIn = useIsSignedIn()
  const queryClient = useQueryClient()

  // The next person to sign in must not see the previous one's cached applications.
  useEffect(() => {
    if (!isSignedIn) queryClient.clear()
  }, [isSignedIn, queryClient])

  if (!isSignedIn) return <AuthPage />

  return (
    <>
      <header className="top-bar">
        <span className="brand">
          <img src="/favicon.svg" alt="" width="28" height="28" />
          Job Tracker
        </span>
        <button className="button quiet" onClick={() => void signOut()}>
          Sign out
        </button>
      </header>
      <main>
        <ApplicationsPage />
      </main>
    </>
  )
}
