import { useEffect, useState } from 'react'

// The JSON that the API sends for /api/status.
type DatabaseStatus = { version: string; time: string }

// The page is always in exactly one of these three states.
type PageState =
  | { kind: 'loading' }
  | { kind: 'error' }
  | { kind: 'ready'; status: DatabaseStatus }

const indiaTime = new Intl.DateTimeFormat('en-IN', {
  dateStyle: 'medium',
  timeStyle: 'medium',
  timeZone: 'Asia/Kolkata',
})

export function App() {
  const [page, setPage] = useState<PageState>({ kind: 'loading' })

  // Runs once, after the page first appears.
  useEffect(() => {
    const request = new AbortController()

    async function load() {
      try {
        const response = await fetch('/api/status', { signal: request.signal })
        if (!response.ok) throw new Error(`The API answered ${response.status}`)
        const status: DatabaseStatus = await response.json()
        setPage({ kind: 'ready', status })
      } catch {
        // A cancelled request is not an error.
        if (!request.signal.aborted) setPage({ kind: 'error' })
      }
    }

    void load()
    return () => request.abort()
  }, [])

  return (
    <main>
      <p className="label">Simulated data</p>
      <h1>KnockTrail</h1>
      {page.kind === 'loading' && <p role="status">Reading from the database…</p>}
      {page.kind === 'error' && (
        <p role="alert">
          <strong>Problem:</strong> the page could not read from the database. Check that it is
          running, then reload this page.
        </p>
      )}
      {page.kind === 'ready' && (
        <dl>
          <dt>Database</dt>
          <dd>PostgreSQL {page.status.version}</dd>
          <dt>Database time (India)</dt>
          <dd>{indiaTime.format(new Date(page.status.time))}</dd>
        </dl>
      )}
    </main>
  )
}
