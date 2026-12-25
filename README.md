# Job Tracker API

A REST API for keeping track of job and internship applications: where you applied, what stage each application is at, and how your search is going.

Built with ASP.NET Core 10, Entity Framework Core and PostgreSQL.

## Features

- Sign-up and sign-in with short-lived access tokens and single-use refresh tokens
- Applications with a status (`Applied`, `Interview`, `Offer`, `Rejected`) and a history of every status change
- Filtering by status, type, date and text, with sorting and paging
- Statistics: totals per status and month, response rate and interview rate

## Run it

You need Docker.

```bash
cp .env.example .env   # then fill in the two values
docker compose up --build
```

Open <http://localhost:8080/scalar> to browse the API and send requests. Call `register` first, then paste the `accessToken` into the page's authentication box.

To run the API outside Docker, for example with a debugger, you also need the .NET 10 SDK:

```bash
docker compose up -d db
cd src/JobTracker.Api
dotnet user-secrets set "Jwt:Key" "<at least 32 characters>"
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Database=jobtracker;Username=jobtracker;Password=<from .env>"
dotnet run
```

## Endpoints

| Method | Path | What it does |
| --- | --- | --- |
| POST | `/api/auth/register` | Create an account and get tokens |
| POST | `/api/auth/login` | Get tokens |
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

## Tests

```bash
dotnet test
```

The tests call the API over HTTP and use a real PostgreSQL, which they start in Docker by themselves.

## How it is organised

```
src/JobTracker.Api/
  Auth/            sign-in endpoints and tokens
  Applications/    application endpoints and queries
  Statistics/      statistics endpoint
  Domain/          the entities and their rules
  Data/            database context and migrations
  Infrastructure/  rate limiting and API docs setup
tests/JobTracker.Api.Tests/
```

## Design decisions

- **Another user's application returns 404, not 403.** A 403 would confirm that the id exists.
- **Status has its own endpoint.** Changing it also writes a history entry, so it cannot be changed as a side effect of editing other fields. The history is what makes the interview rate correct for applications that were rejected later.
- **Refresh tokens are stored as hashes and work once.** If a used token comes back, it may have been stolen, so all of that user's sessions end.
- **Tests use PostgreSQL instead of an in-memory database.** Text search and date grouping run in the database, and an in-memory substitute would not behave the same.
