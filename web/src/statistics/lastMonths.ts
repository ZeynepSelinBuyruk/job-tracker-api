import type { Statistics } from '../api/types'

/** The last 12 months, oldest first. The API leaves out months without applications; here they are 0. */
export function lastMonths(byMonth: Statistics['byMonth'], now: Date) {
  return Array.from({ length: 12 }, (_, index) => {
    const date = new Date(now.getFullYear(), now.getMonth() - 11 + index, 1)
    const year = date.getFullYear()
    const month = date.getMonth() + 1
    return {
      key: `${year}-${month}`,
      name: date.toLocaleDateString('en-US', { month: 'short' }),
      longName: date.toLocaleDateString('en-GB', { month: 'long', year: 'numeric' }),
      count: byMonth.find((m) => m.year === year && m.month === month)?.count ?? 0,
    }
  })
}
