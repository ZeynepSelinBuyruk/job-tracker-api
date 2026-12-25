import { useState } from 'react'
import { useApplications, useStatistics, type Filters } from '../api/queries'
import { sorts, statuses, types, type Application } from '../api/types'
import { StatisticsPanel } from '../statistics/StatisticsPanel'
import { formatDay } from '../ui/dates'
import { ErrorMessage } from '../ui/ErrorMessage'
import { useDebounced } from '../ui/useDebounced'
import { EditApplicationDialog, NewApplicationDialog } from './ApplicationDialog'
import { StatusSelect } from './StatusSelect'

const noFilters: Filters = { status: '', type: '', search: '', sort: 'Newest', page: 1 }

export function ApplicationsPage() {
  const [filters, setFilters] = useState(noFilters)
  const [open, setOpen] = useState<Application | 'new' | null>(null)
  const search = useDebounced(filters.search.trim())
  const applications = useApplications({ ...filters, search })
  const statistics = useStatistics()

  // A new filter gives a different list, so it starts again from the first page.
  const filterBy = (change: Partial<Filters>) => setFilters({ ...filters, page: 1, ...change })
  const isFiltered = Boolean(filters.status || filters.type || filters.search)
  const close = () => setOpen(null)

  return (
    <>
      <div className="page-title">
        <h1>Applications</h1>
        <button className="button primary" onClick={() => setOpen('new')}>
          Add application
        </button>
      </div>

      <ErrorMessage error={statistics.error} />
      {statistics.data && <StatisticsPanel statistics={statistics.data} />}

      <div className="filters">
        <div className="tabs" role="group" aria-label="Filter by status">
          {(['', ...statuses] as const).map((status) => (
            <button
              key={status}
              aria-pressed={filters.status === status}
              onClick={() => filterBy({ status })}
            >
              {status || 'All'}{' '}
              <span className="hint">
                {status ? statistics.data?.byStatus[status] : statistics.data?.total}
              </span>
            </button>
          ))}
        </div>
        <input
          type="search"
          aria-label="Search company or position"
          placeholder="Search company or position"
          maxLength={100}
          value={filters.search}
          onChange={(e) => filterBy({ search: e.target.value })}
        />
        <select
          aria-label="Filter by type"
          value={filters.type}
          onChange={(e) => filterBy({ type: e.target.value as Filters['type'] })}
        >
          <option value="">Jobs and internships</option>
          {types.map((type) => (
            <option key={type} value={type}>{`${type}s`}</option>
          ))}
        </select>
        <select
          aria-label="Sort by"
          value={filters.sort}
          onChange={(e) => filterBy({ sort: e.target.value as Filters['sort'] })}
        >
          {sorts.map((sort) => (
            <option key={sort} value={sort}>
              {sort === 'Company' ? 'Company A to Z' : `${sort} first`}
            </option>
          ))}
        </select>
      </div>

      <ErrorMessage error={applications.error} />
      {applications.isPending && <p className="muted">Loading…</p>}

      {applications.data?.items.length === 0 && (
        <div className="card empty">
          {isFiltered ? (
            <>
              <p>No application matches these filters.</p>
              <button className="button" onClick={() => setFilters(noFilters)}>
                Clear filters
              </button>
            </>
          ) : (
            <p>Nothing here yet. Add the first place you applied to.</p>
          )}
        </div>
      )}

      {applications.data && applications.data.items.length > 0 && (
        <>
          <ul className="card applications">
            {applications.data.items.map((application) => (
              <li key={application.id}>
                <div className="summary">
                  <button className="link title" onClick={() => setOpen(application)}>
                    {application.position}
                  </button>
                  <p>
                    {[application.company, application.location].filter(Boolean).join(', ')}
                    {application.postingUrl && (
                      <>
                        {' · '}
                        <a href={application.postingUrl} target="_blank" rel="noreferrer">
                          Posting
                        </a>
                      </>
                    )}
                  </p>
                </div>
                <span className="muted">{application.type}</span>
                <time className="muted" dateTime={application.appliedOn}>
                  {formatDay(application.appliedOn)}
                </time>
                <StatusSelect application={application} />
              </li>
            ))}
          </ul>
          <Pager
            page={filters.page}
            pageCount={Math.ceil(applications.data.totalCount / applications.data.pageSize)}
            onChange={(page) => setFilters({ ...filters, page })}
          />
        </>
      )}

      {open === 'new' && <NewApplicationDialog onClose={close} />}
      {open && open !== 'new' && <EditApplicationDialog application={open} onClose={close} />}
    </>
  )
}

interface PagerProps {
  page: number
  pageCount: number
  onChange: (page: number) => void
}

function Pager({ page, pageCount, onChange }: PagerProps) {
  if (pageCount <= 1) return null

  return (
    <nav className="pager" aria-label="Pages">
      <button className="button" disabled={page <= 1} onClick={() => onChange(page - 1)}>
        Previous
      </button>
      <span>{`Page ${page} of ${pageCount}`}</span>
      <button className="button" disabled={page >= pageCount} onClick={() => onChange(page + 1)}>
        Next
      </button>
    </nav>
  )
}
