import { useChangeStatus } from '../api/queries'
import { statuses, type Application, type Status } from '../api/types'
import { ErrorMessage } from '../ui/ErrorMessage'

export function StatusSelect({ application }: { application: Application }) {
  const change = useChangeStatus(application.id)
  // Show the chosen status at once; if saving fails, it falls back to the saved one.
  const status = change.isPending ? change.variables : application.status

  return (
    <div>
      <span className={`status ${status.toLowerCase()}`}>
        <select
          aria-label={`Status of ${application.position} at ${application.company}`}
          value={status}
          disabled={change.isPending}
          onChange={(e) => change.mutate(e.target.value as Status)}
        >
          {statuses.map((option) => (
            <option key={option}>{option}</option>
          ))}
        </select>
      </span>
      <ErrorMessage error={change.error} />
    </div>
  )
}
