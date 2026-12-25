import type { FormEvent, ReactNode } from 'react'
import {
  statuses,
  types,
  type Application,
  type ApplicationDetails,
  type ApplicationType,
  type Status,
} from '../api/types'
import { today } from '../ui/dates'

export type FormValues = ApplicationDetails & { status: Status }

interface Props {
  /** The application being edited, or undefined when adding a new one. */
  application?: Application
  onSubmit: (values: FormValues) => void
  children: ReactNode
}

export function ApplicationForm({ application, onSubmit, children }: Props) {
  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const data = new FormData(event.currentTarget)
    const text = (name: string) => String(data.get(name) ?? '').trim()

    onSubmit({
      company: text('company'),
      position: text('position'),
      type: text('type') as ApplicationType,
      appliedOn: text('appliedOn'),
      status: (text('status') || 'Applied') as Status,
      location: text('location') || null,
      postingUrl: text('postingUrl') || null,
      notes: text('notes') || null,
    })
  }

  // The limits match the API's. The pattern stops values that contain only spaces.
  return (
    <form className="stack" onSubmit={submit}>
      <label>
        Company
        <input name="company" required maxLength={200} pattern=".*\S.*" defaultValue={application?.company} />
      </label>
      <label>
        Position
        <input name="position" required maxLength={200} pattern=".*\S.*" defaultValue={application?.position} />
      </label>
      <div className="pair">
        <label>
          Type
          <select name="type" defaultValue={application?.type}>
            {types.map((type) => (
              <option key={type}>{type}</option>
            ))}
          </select>
        </label>
        <label>
          Applied on
          <input name="appliedOn" type="date" required defaultValue={application?.appliedOn ?? today()} />
        </label>
      </div>
      <div className="pair">
        <label>
          Location <span className="hint">optional</span>
          <input name="location" maxLength={200} defaultValue={application?.location ?? ''} />
        </label>
        {/* An existing application's status is changed in the list, where it is also recorded. */}
        {!application && (
          <label>
            Status
            <select name="status">
              {statuses.map((status) => (
                <option key={status}>{status}</option>
              ))}
            </select>
          </label>
        )}
      </div>
      <label>
        Link to the posting <span className="hint">optional</span>
        <input
          name="postingUrl"
          type="url"
          maxLength={2000}
          pattern="https?://.+"
          title="A link that starts with http:// or https://"
          placeholder="https://"
          defaultValue={application?.postingUrl ?? ''}
        />
      </label>
      <label>
        Notes <span className="hint">optional</span>
        <textarea name="notes" rows={4} maxLength={4000} defaultValue={application?.notes ?? ''} />
      </label>
      {children}
    </form>
  )
}
