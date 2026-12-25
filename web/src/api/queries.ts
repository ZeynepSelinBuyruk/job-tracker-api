import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from './client'
import type {
  Application,
  ApplicationDetails,
  ApplicationType,
  Page,
  Sort,
  Statistics,
  Status,
  StatusChange,
} from './types'

export interface Filters {
  status: Status | ''
  type: ApplicationType | ''
  search: string
  sort: Sort
  page: number
}

export function useApplications(filters: Filters) {
  return useQuery({
    queryKey: ['applications', filters],
    queryFn: () => {
      const params = new URLSearchParams({ sort: filters.sort, page: String(filters.page) })
      if (filters.status) params.set('status', filters.status)
      if (filters.type) params.set('type', filters.type)
      if (filters.search) params.set('search', filters.search)
      return api<Page<Application>>('GET', `/api/applications?${params}`)
    },
    // Keep the old rows on screen while the next ones load, so the list does not flash.
    placeholderData: keepPreviousData,
  })
}

export function useStatistics() {
  return useQuery({
    queryKey: ['statistics'],
    queryFn: () => api<Statistics>('GET', '/api/statistics'),
  })
}

export function useHistory(id: string) {
  return useQuery({
    queryKey: ['history', id],
    queryFn: () => api<StatusChange[]>('GET', `/api/applications/${id}/history`),
  })
}

export function useCreateApplication() {
  return useChange((application: ApplicationDetails & { status: Status }) =>
    api<Application>('POST', '/api/applications', application),
  )
}

export function useUpdateApplication(id: string) {
  return useChange((details: ApplicationDetails) =>
    api<Application>('PUT', `/api/applications/${id}`, details),
  )
}

export function useChangeStatus(id: string) {
  return useChange((status: Status) =>
    api<Application>('PATCH', `/api/applications/${id}/status`, { status }),
  )
}

export function useDeleteApplication(id: string) {
  return useChange(() => api<void>('DELETE', `/api/applications/${id}`), ['applications', 'statistics'])
}

/** Any change can affect the list, the statistics and the history, so all of them reload. */
function useChange<TInput, TResult>(
  mutationFn: (input: TInput) => Promise<TResult>,
  affected = ['applications', 'statistics', 'history'],
) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn,
    onSuccess: () => Promise.all(affected.map((name) => queryClient.invalidateQueries({ queryKey: [name] }))),
  })
}
