import { cleanup, render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { afterEach, expect, test, vi } from 'vitest'
import { ApplicationForm } from './ApplicationForm'

afterEach(cleanup)

test('sends trimmed values and null for optional fields left empty', async () => {
  const onSubmit = vi.fn()
  render(
    <ApplicationForm onSubmit={onSubmit}>
      <button>Save</button>
    </ApplicationForm>,
  )

  await userEvent.type(screen.getByLabelText('Company'), ' Acme ')
  await userEvent.type(screen.getByLabelText('Position'), 'Intern')
  await userEvent.selectOptions(screen.getByLabelText('Type'), 'Internship')
  await userEvent.click(screen.getByText('Save'))

  expect(onSubmit).toHaveBeenCalledWith(
    expect.objectContaining({
      company: 'Acme',
      position: 'Intern',
      type: 'Internship',
      status: 'Applied',
      location: null,
      postingUrl: null,
      notes: null,
    }),
  )
})

test('does not submit without a company', async () => {
  const onSubmit = vi.fn()
  render(
    <ApplicationForm onSubmit={onSubmit}>
      <button>Save</button>
    </ApplicationForm>,
  )

  await userEvent.type(screen.getByLabelText('Position'), 'Intern')
  await userEvent.click(screen.getByText('Save'))

  expect(onSubmit).not.toHaveBeenCalled()
})
