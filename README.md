# Job Tracker

A web app for keeping track of job and internship applications: where you applied, what stage each application is at, and how your search is going.

**[Live demo](https://job-tracker-i4od.onrender.com)**: press "Try the demo", no sign-up needed. The first visit can take about a minute, because the free server sleeps when nobody uses it.

The API is built with ASP.NET Core 10, Entity Framework Core and PostgreSQL. The interface is built with React and TypeScript.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/applications-dark.png">
  <img src="docs/images/applications.png" alt="The applications page: totals, a monthly chart, filters and a list of applications with their status">
</picture>

## Features

- Sign-up and sign-in with short-lived access tokens and single-use refresh tokens
- Applications with a status (`Applied`, `Interview`, `Offer`, `Rejected`) and a history of every status change
- Filtering by status, type, date and text, with sorting and paging
- A demo that needs no sign-up: every visitor gets a temporary account with sample data
- Statistics: totals per status and month, response rate and interview rate

## Screenshots

| Details and status history | On a phone |
| --- | --- |
| <img src="docs/images/details.png" width="620" alt="The details of one application, with the date of each status change above the form"> | <img src="docs/images/mobile.png" width="230" alt="The applications page on a narrow screen"> |

The companies and applications in the pictures are made up.

## Design decisions

- **Another user's application returns 404, not 403.** A 403 would confirm that the id exists.
- **Status has its own endpoint.** Changing it also writes a history entry, so it cannot be changed as a side effect of editing other fields. The history is what makes the interview rate correct for applications that were rejected later.
- **Refresh tokens are stored as hashes and work once.** If a used token comes back, it may have been stolen, so all of that user's sessions end.
- **The API serves the interface.** Both share one address and one container, so there is no CORS setup and only one thing to deploy.
- **The browser renews tokens one request at a time.** Reusing a refresh token ends every session, so a lock stops two requests or two tabs from sending the same one.
- **Demo visitors do not share an account.** Each gets a new one, so nobody sees or breaks someone else's data. Starting a demo also deletes the ones older than 24 hours, so no background job is needed.
- **Tests use PostgreSQL instead of an in-memory database.** Text search and date grouping run in the database, and an in-memory substitute would not behave the same.

## API

| Method | Path | What it does |
| --- | --- | --- |
| POST | `/api/auth/register` | Create an account and get tokens |
| POST | `/api/auth/login` | Get tokens |
| POST | `/api/auth/demo` | Get tokens for a temporary account with sample data |
| POST | `/api/auth/refresh` | Swap a refresh token for a new pair |
| POST | `/api/auth/logout` | Revoke a refresh token |
| GET | `/api/applications` | List, filter, sort and page |
| POST | `/api/applications` | Add an application |
| GET | `/api/applications/{id}` | Get one application |
| PUT | `/api/applications/{id}` | Edit its details |
| PATCH | `/api/applications/{id}/status` | Move it to another status |
| GET | `/api/applications/{id}/history` | See its status changes |
| DELETE | `/api/applications/{id}` | Delete it |
| GET | `/api/statistics` | Get the numbers for all your applications |

The list accepts `status`, `type`, `search`, `appliedFrom`, `appliedTo`, `sort` (`Newest`, `Oldest`, `Company`), `page` and `pageSize`:

```
GET /api/applications?status=Interview&search=backend&appliedFrom=2026-01-01
```

## Project structure

```
src/JobTracker.Api/
  Auth/            sign-in endpoints and tokens
  Applications/    application endpoints and queries
  Statistics/      statistics endpoint
  Domain/          the entities and their rules
  Data/            database context and migrations
  Infrastructure/  rate limiting, API docs and serving the web app
tests/JobTracker.Api.Tests/
web/src/
  api/             calls to the API and the signed-in session
  auth/            sign-in page
  applications/    list, filters and forms
  statistics/      numbers and monthly chart
  ui/              small shared pieces
```

## Local setup

### With Docker

You need [Docker Desktop](https://www.docker.com/products/docker-desktop/), and it must be running.

1. Copy `.env.example` to a new file named `.env` and fill in the two values.
2. Run `docker compose up --build` in the project folder.
3. Open `localhost:8080` in the browser.

If the `api` container stops right away, `docker compose logs api` shows the reason. Usually `JWT_KEY` is shorter than 32 characters.

### Without Docker

You need the .NET 10 SDK, Node.js 22 or newer and PostgreSQL.

1. Create a database, for example in pgAdmin or `psql`:

   ```sql
   CREATE ROLE jobtracker LOGIN PASSWORD '<choose a password>';
   CREATE DATABASE jobtracker OWNER jobtracker;
   ```

2. Build the interface:

   ```bash
   cd web
   npm install
   npm run build
   ```

3. Save the settings and start the API. The settings are kept in your user profile, outside the project:

   ```bash
   cd ../src/JobTracker.Api
   dotnet user-secrets set "Jwt:Key" "<at least 32 characters>"
   dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Database=jobtracker;Username=jobtracker;Password=<the password>"
   dotnet run
   ```

The API creates the tables when it starts. Open `localhost:8080` in the browser.

### Development

The API docs are at `localhost:8080/scalar`. To send requests from that page, call `register` and paste the `accessToken` into the authentication box.

Keep `dotnet run` going and start `npm run dev` in `web`. The address it prints reloads as you edit the interface and passes `/api` requests on to the API.

To use the database from Docker with `dotnet run`, start it with `docker compose up -d db` and add `Port=5433` to the connection string.

## Tests

```bash
dotnet test
cd web && npm test
```

The API tests call the API over HTTP and use a real PostgreSQL, which they start in Docker by themselves, so Docker must be running.

## Deployment

The app can be hosted for free on [Render](https://render.com), with its database on [Neon](https://neon.com):

1. Create a Neon project in the Frankfurt region. Copy the connection string from its **Connect** window.
2. In Render, choose **New > Blueprint**, pick this repository and paste the connection string when asked. `render.yaml` holds the other settings.

The free app sleeps after 15 minutes without visitors, and the next visit takes about a minute to wake it.
