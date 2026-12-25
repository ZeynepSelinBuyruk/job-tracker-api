import { useEffect, useState } from 'react'

/** Returns the value once it has stopped changing, so typing does not send a request per key. */
export function useDebounced<T>(value: T, delay = 300) {
  const [settled, setSettled] = useState(value)

  useEffect(() => {
    const timer = setTimeout(() => setSettled(value), delay)
    return () => clearTimeout(timer)
  }, [value, delay])

  return settled
}
