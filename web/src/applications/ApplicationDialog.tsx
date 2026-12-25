import { useEffect, useRef, useState, type ReactNode } from 'react'
import {
  useCreateApplication,
  useDeleteApplication,
  useHistory,
  useUpdateApplication,
} from '../api/queries'
import type { Application } from '../api/types'
import { formatTimestamp } from '../ui/dates'
import { ErrorMessage } from '../ui/ErrorMessage'
import { ApplicationForm } from './ApplicationForm'

export function NewApplicationDialog({ onClose }: { onClose: () => void }) {
  const create = useCreateApplication()

  return (
    <Dialog title="Add application" onClose={onClose}>
      <ApplicationForm onSubmit={(values) => create.mutate(values, { onSuccess: onClose })}>
        <ErrorMessage error={create.error} />
        <div className="actions">
          <button className="button primary" disabled={create.isPending}>
            Add application
          </button>
        </div>
      </ApplicationForm>
    </Dialog>
  )
}

interface EditProps {
  application: Application
  onClose: () => void
}

export function EditApplicationDialog({ application, onClose }: EditProps) {
  const update = useUpdateApplication(application.id)
  const remove = useDeleteApplication(application.id)
  const [isConfirming, setIsConfirming] = useState(false)
  const isBusy = update.isPending || remove.isPending

  return (
    <Dialog title={application.company} onClose={onClose}>
      <History id={application.id} />
      <ApplicationForm
        application={application}
        onSubmit={(values) => update.mutate(values, { onSuccess: onClose })}
      >
        <ErrorMessage error={update.error ?? remove.error} />
        <div className="actions">
          {isConfirming ? (
            <>
              <button
                type="button"
                className="button danger"
                disabled={isBusy}
                onClick={() => remove.mutate(undefined, { onSuccess: onClose })}
              >
                Delete for good
              </button>
              <button type="button" className="button quiet" onClick={() => setIsConfirming(false)}>
                Keep it
              </button>
            </>
          ) : (
            <button type="button" className="button quiet" onClick={() => setIsConfirming(true)}>
              Delete
            </button>
          )}
          <button className="button primary" disabled={isBusy}>
            Save changes
          </button>
        </div>
      </ApplicationForm>
    </Dialog>
  )
}

function History({ id }: { id: string }) {
  const history = useHistory(id)

  return (
    <section aria-label="Status history">
      <ErrorMessage error={history.error} />
      <ol className="history">
        {history.data?.map((change, index) => (
          <li key={index}>
            <span className={`status ${change.status.toLowerCase()}`}>{change.status}</span>
            <time className="hint" dateTime={change.changedAt}>
              {formatTimestamp(change.changedAt)}
            </time>
          </li>
        ))}
      </ol>
    </section>
  )
}

/** The browser's own modal dialog: it traps focus and closes with Escape by itself. */
function Dialog({ title, onClose, children }: { title: string; onClose: () => void; children: ReactNode }) {
  const ref = useRef<HTMLDialogElement>(null)

  useEffect(() => {
    if (!ref.current?.open) ref.current?.showModal()
  }, [])

  return (
    <dialog ref={ref} onClose={onClose} aria-labelledby="dialog-title">
      <header>
        <h2 id="dialog-title">{title}</h2>
        <button className="button quiet" onClick={onClose}>
          Close
        </button>
      </header>
      {children}
    </dialog>
  )
}
