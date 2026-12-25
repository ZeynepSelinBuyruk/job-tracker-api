const dayFormat = new Intl.DateTimeFormat('en-GB', { day: 'numeric', month: 'short', year: 'numeric' })

/** Formats "2026-03-10". The added time makes it local; without it, it would be read as UTC. */
export const formatDay = (day: string) => dayFormat.format(new Date(`${day}T00:00`))

export const formatTimestamp = (timestamp: string) => dayFormat.format(new Date(timestamp))

/** Today as "2026-03-10" in the user's time zone. */
export function today() {
  const now = new Date()
  const month = String(now.getMonth() + 1).padStart(2, '0')
  return `${now.getFullYear()}-${month}-${String(now.getDate()).padStart(2, '0')}`
}
