import { useMutation } from '@tanstack/react-query'
import { useState, type FormEvent } from 'react'
import { register, signIn, startDemo } from '../api/client'
import { ErrorMessage } from '../ui/ErrorMessage'

export function AuthPage() {
  const [isNew, setIsNew] = useState(false)
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const submit = useMutation({
    mutationFn: () => (isNew ? register(email, password) : signIn(email, password)),
  })

  const demo = useMutation({ mutationFn: startDemo })

  function onSubmit(event: FormEvent) {
    event.preventDefault()
    submit.mutate()
  }

  function switchMode() {
    setIsNew(!isNew)
    submit.reset()
  }

  return (
    <main className="auth">
      <img src="/favicon.svg" alt="" width="48" height="48" />
      <h1>{isNew ? 'Create your account' : 'Sign in to Job Tracker'}</h1>
      <p className="muted">Every application, its status and your progress in one place.</p>

      <form className="card stack" onSubmit={onSubmit}>
        <label>
          E-mail
          <input
            type="email"
            autoComplete="email"
            required
            maxLength={254}
            value={email}
            onChange={(e) => setEmail(e.target.value)}
          />
        </label>
        <label>
          Password
          <input
            type="password"
            autoComplete={isNew ? 'new-password' : 'current-password'}
            required
            minLength={isNew ? 8 : undefined}
            maxLength={128}
            aria-describedby={isNew ? 'password-rules' : undefined}
            value={password}
            onChange={(e) => setPassword(e.target.value)}
          />
        </label>
        {isNew && (
          <p id="password-rules" className="hint">
            At least 8 characters, with an upper-case letter, a lower-case letter and a digit.
          </p>
        )}
        <ErrorMessage error={submit.error} />
        <button className="button primary" disabled={submit.isPending}>
          {isNew ? 'Create account' : 'Sign in'}
        </button>
      </form>

      <p>
        {isNew ? 'Already have an account?' : 'New here?'}{' '}
        <button className="link" onClick={switchMode}>
          {isNew ? 'Sign in' : 'Create an account'}
        </button>
      </p>

      <div className="demo">
        <button className="button" disabled={demo.isPending} onClick={() => demo.mutate()}>
          {demo.isPending ? 'Preparing the demo…' : 'Try the demo'}
        </button>
        <p className="hint">Sample data, no sign-up. Your changes are deleted after 24 hours.</p>
        <ErrorMessage error={demo.error} />
      </div>
    </main>
  )
}
