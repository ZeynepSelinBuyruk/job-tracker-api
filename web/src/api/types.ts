export const statuses = ['Applied', 'Interview', 'Offer', 'Rejected'] as const
export type Status = (typeof statuses)[number]

export const types = ['Job', 'Internship'] as const
export type ApplicationType = (typeof types)[number]

export const sorts = ['Newest', 'Oldest', 'Company'] as const
export type Sort = (typeof sorts)[number]

/** The fields a user can edit. Dates are plain "2026-03-10" strings, as the API sends them. */
export interface ApplicationDetails {
  company: string
  position: string
  type: ApplicationType
  appliedOn: string
  location: string | null
  postingUrl: string | null
  notes: string | null
}

export interface Application extends ApplicationDetails {
  id: string
  status: Status
  createdAt: string
  updatedAt: string
}

export interface Page<T> {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
}

export interface StatusChange {
  status: Status
  changedAt: string
}

export interface Statistics {
  total: number
  byStatus: Record<Status, number>
  responseRate: number
  interviewRate: number
  byMonth: { year: number; month: number; count: number }[]
}

export interface Tokens {
  accessToken: string
  refreshToken: string
}
