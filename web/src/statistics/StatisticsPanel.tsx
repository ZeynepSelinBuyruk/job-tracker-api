import type { Statistics } from '../api/types'
import { lastMonths } from './lastMonths'

const percent = (rate: number) => `${Math.round(rate * 100)}%`

export function StatisticsPanel({ statistics }: { statistics: Statistics }) {
  const months = lastMonths(statistics.byMonth, new Date())
  const highest = Math.max(...months.map((m) => m.count), 1)

  return (
    <section className="card statistics" aria-label="Statistics">
      <dl className="tiles">
        <Tile label="Applications" value={String(statistics.total)} note="in total" />
        <Tile label="Response rate" value={percent(statistics.responseRate)} note="got an answer" />
        <Tile label="Interview rate" value={percent(statistics.interviewRate)} note="reached an interview" />
      </dl>

      <figure>
        <figcaption>Applications per month</figcaption>
        <ol className="columns">
          {months.map((month) => (
            <li key={month.key} title={`${month.longName}: ${month.count}`}>
              <span className="count">{month.count || ''}</span>
              <span className="column" style={{ height: `${(month.count / highest) * 72}px` }} />
              <span className="month" aria-hidden>{month.name}</span>
              <span className="visually-hidden">{`${month.longName}: ${month.count}`}</span>
            </li>
          ))}
        </ol>
      </figure>
    </section>
  )
}

function Tile({ label, value, note }: { label: string; value: string; note: string }) {
  return (
    <div>
      <dt>{label}</dt>
      <dd>
        <strong>{value}</strong>
        <span className="hint">{note}</span>
      </dd>
    </div>
  )
}
