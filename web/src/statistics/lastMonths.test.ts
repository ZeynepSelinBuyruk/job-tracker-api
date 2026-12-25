import { expect, test } from 'vitest'
import { lastMonths } from './lastMonths'

test('covers 12 months across a year change and fills the gaps with zero', () => {
  const months = lastMonths(
    [
      { year: 2025, month: 1, count: 9 },
      { year: 2025, month: 12, count: 3 },
      { year: 2026, month: 2, count: 1 },
    ],
    new Date(2026, 1, 28),
  )

  expect(months).toHaveLength(12)
  expect(months[0]?.longName).toBe('March 2025')
  expect(months.map((m) => m.count)).toEqual([0, 0, 0, 0, 0, 0, 0, 0, 0, 3, 0, 1])
})
