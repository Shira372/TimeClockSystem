# TimeClock — Time Attendance System

A full-stack **Time Clock / Attendance** application: a **Clean Architecture ASP.NET Core (.NET 8)** API and a **React + TypeScript** dashboard. Employees register, log in, and clock in/out; managers get auditable, accurate attendance records.

The defining design constraint is that attendance timestamps are **never trusted from the client** and **not blindly trusted from the server** — they come from an authoritative external time service ([timeapi.io](https://timeapi.io)), with a resilient, *auditable* fallback when that service is unavailable.

> **Monorepo:** the backend lives in [`src/`](#solution-structure) + [`tests/`](#testing); the frontend lives in [`client/`](#frontend-client).

---

## Table of contents

- [Highlights](#highlights)
- [Architecture](#architecture)
- [Solution structure](#solution-structure)
- [Getting started](#getting-started)
- [Configuration](#configuration)
- [API reference](#api-reference)
- [Edge cases & robustness](#edge-cases--robustness)
- [The time-source design](#the-time-source-design)
- [Database integrity](#database-integrity)
- [Frontend (client)](#frontend-client)
- [Testing](#testing)
- [Design decisions & trade-offs](#design-decisions--trade-offs)
- [Possible next steps](#possible-next-steps)

---

## Highlights

- **Clean Architecture** — four separate projects with a compile-time-enforced dependency rule.
- **JWT authentication** — register / login, bearer tokens, `Employee` / `Admin` roles seeded at startup.
- **Clock in / out** with business rules enforced in the domain *and* at the database level.
- **Authoritative external time** behind `ITimeProvider`, with **retry + timeout + circuit breaker** (Polly) and a server-clock fallback that **flags** unverified timestamps.
- **Cross-midnight handling** — a daily summary that splits overnight shifts across calendar days.
- **Beautiful React dashboard** — Vite + TypeScript + Tailwind + shadcn/ui, with a live shift timer, history, and a daily-hours visualization.
- **24 automated backend tests** (incl. 5 cross-midnight) and a verified end-to-end flow.

---

## Architecture

Clean Architecture as **separate projects**. Dependencies point strictly inward; the compiler enforces it because an inner project has no reference to an outer one.


```

┌──────────────────────────────────────────────────────┐
│  TimeClock.Api        Controllers, JWT pipeline,      │
│  (ASP.NET Core)       ProblemDetails, CORS, Swagger    │
└───────────────┬──────────────────────┬───────────────┘
│ references           │ references
┌───────────────▼───────────┐  ┌────────▼───────────────┐
│  TimeClock.Application     │  │  TimeClock.Infrastructure│
│  use-cases, DTOs,          │◄─┤  EF Core, HTTP time      │
│  interfaces (ports)        │  │  client, Identity, JWT   │
└───────────────┬────────────┘  └────────┬───────────────┘
│ references             │ references
┌───────────────▼────────────────────────▼───────────────┐
│  TimeClock.Domain  entities + invariants, zero deps     │
└──────────────────────────────────────────────────────────┘

```

- **Domain** — pure C#, no dependencies. `TimeEntry` is the aggregate root and enforces every timing invariant; callers cannot construct an invalid state.
- **Application** — use-cases (`AttendanceService`, `DailySummaryCalculator`) and the **ports** (`ITimeProvider`, `ITimeEntryRepository`, `IUnitOfWork`, `ITokenService`, `IAuthService`). Knows nothing about EF Core or HTTP.
- **Infrastructure** — the only place EF Core, `HttpClient`, ASP.NET Identity, and JWT signing appear. Implements the Application ports.
- **Api** — a thin HTTP boundary: routing, auth, CORS, and translating exceptions into RFC 7807 responses.

---

## Solution structure


```

TimeClockApi/
├── TimeClockApi.sln
├── src/
│   ├── TimeClock.Domain/
│   │   ├── Entities/TimeEntry.cs          # aggregate root; all invariants
│   │   ├── Enums/TimeSource.cs            # External | Fallback
│   │   └── Exceptions/                    # DomainException + specific rules
│   ├── TimeClock.Application/
│   │   ├── Abstractions/                  # ports (interfaces)
│   │   ├── Authorization/Roles.cs
│   │   ├── Dtos/                          # Auth + Attendance DTOs
│   │   └── Services/
│   │       ├── AttendanceService.cs       # clock-in/out use-cases
│   │       └── DailySummaryCalculator.cs  # cross-midnight hour splitting
│   ├── TimeClock.Infrastructure/
│   │   ├── Identity/ApplicationUser.cs
│   │   ├── Persistence/                   # DbContext, configs, repo, UnitOfWork, migrations, seeding
│   │   ├── Time/                          # timeapi.io client (Polly-wrapped) + options
│   │   ├── Auth/                          # JWT token service + Identity-backed auth
│   │   └── DependencyInjection.cs         # composition root
│   └── TimeClock.Api/
│       ├── Api/                           # ClaimsPrincipal ext, DomainExceptionHandler
│       ├── Controllers/                   # AuthController, AttendanceController
│       ├── Program.cs                     # pipeline: CORS, auth, Swagger, migrate-on-start
│       └── appsettings*.json
├── tests/
│   └── TimeClock.Tests/                   # xUnit: Domain, Application, Infrastructure
└── client/                                # React + Vite + TS dashboard

```

---

## Getting started

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- SQL Server **LocalDB** (the default connection targets `(localdb)\MSSQLLocalDB`)
- [Node.js](https://nodejs.org) 18.18+ / 20.9+ (for the client)

### 1. Run the backend

```bash
# from the repo root
dotnet run --project src/TimeClock.Api --launch-profile http

```

On startup the API **applies pending migrations** and **seeds the `Employee`/`Admin` roles** automatically.

* API: `http://localhost:5064`
* Swagger UI: `http://localhost:5064/swagger`

> The `http` launch profile binds HTTP only, which keeps `UseHttpsRedirection` from redirecting the SPA's requests during development. For an HTTPS run use the default profile (`https://localhost:7163`).

### 2. Run the frontend

```bash
cd client
npm install
npm run dev

```

* App: `http://localhost:5173` (the API's CORS policy already allows this origin)

Register a new account in the UI, or log in. That's it.

---

## Configuration

Backend settings live in `src/TimeClock.Api/appsettings.json`, overridden by `appsettings.Development.json`.

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=TimeClockDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
  },
  "Jwt": {
    "Issuer": "TimeClockApi",
    "Audience": "TimeClockApiClients",
    "SigningKey": "YourSuperSecretFallbackDevelopmentKey123!",
    "ExpiryMinutes": 60
  },
  "TimeApi": {
    "BaseUrl": "[https://timeapi.io](https://timeapi.io)",
    "TimeZone": "Etc/UTC"
  },
  "Cors": {
    "AllowedOrigins": [ "http://localhost:5173" ]
  }
}

```

The frontend reads `VITE_API_BASE_URL` (see `client/.env.example`); it defaults to `http://localhost:5064`.

### 🛡️ Security & Production Readiness

For development and straightforward review/evaluation, the `Jwt:SigningKey` is currently pre-filled with a placeholder inside `appsettings.Development.json` so the solution runs out-of-the-box.

For real production deployments, this configuration should be securely migrated to **User Secrets** or **Environment Variables** to prevent credential leakage:

```bash
dotnet user-secrets set "Jwt:SigningKey" "<your-secure-32-character-key>" --project src/TimeClock.Api

```

---

## API reference

All attendance endpoints require `Authorization: Bearer <token>`.

### Auth

| Method | Route | Auth | Body | Returns |
| --- | --- | --- | --- | --- |
| `POST` | `/api/auth/register` | none | `{ email, fullName, password }` | `200` token payload / `400` |
| `POST` | `/api/auth/login` | none | `{ email, password }` | `200` token payload / `401` |

### Attendance

| Method | Route | Auth | Returns |
| --- | --- | --- | --- |
| `POST` | `/api/attendance/clock-in` | JWT | `200` entry / `409` if already clocked in |
| `POST` | `/api/attendance/clock-out` | JWT | `200` entry / `409` if not clocked in |
| `GET` | `/api/attendance/status` | JWT | `200` `{ isClockedIn, openEntry }` |
| `GET` | `/api/attendance/history?from=&to=` | JWT | `200` list of entries (most recent first) |
| `GET` | `/api/attendance/summary?from=&to=` | JWT | `200` per-day worked hours (cross-midnight aware) |

---

## Edge cases & robustness

This system was built around the edge cases, not despite them.

### Preventing double clock-in (defence in depth)

1. **Domain** — `TimeEntry` guards its own state; you can't close an entry twice or close one not open.
2. **Service** — `AttendanceService` checks for an existing open entry before creating one.
3. **Database** — a SQL Server **filtered unique index** makes a second open entry physically impossible:

```sql
CREATE UNIQUE INDEX [UX_TimeEntries_OpenPerEmployee]
    ON [TimeEntries] ([EmployeeId]) WHERE [ClockOutUtc] IS NULL;

```

4. **Race handling** — if two concurrent clock-ins slip past the service check, the index rejects the second write; `UnitOfWork` catches the unique-violation `DbUpdateException` and rethrows it as the domain `AlreadyClockedInException`, so the API still returns a clean **409**, never a 500.

### Shifts that cross midnight

Timestamps are absolute UTC, so a shift from 22:00 to 06:00 already computes the correct *duration*. The subtle part is **reporting**: `DailySummaryCalculator` walks each shift one calendar day at a time and credits each day with only the hours worked within it (e.g. 22:00→06:00 = **2h** on day one, **6h** on day two; a 25-hour shift becomes 1h / 24h / 0h…). This is a pure function with dedicated unit tests.

### Retry / resilience for the external time API

The typed `HttpClient` for timeapi.io uses Polly v8's **standard resilience pipeline**: per-attempt timeout (2s), total timeout (8s), **exponential-backoff retries** (2), and a **circuit breaker** that fails fast when the endpoint is unhealthy — then a graceful fallback (below).

### Network / auth failures (frontend)

The API client distinguishes **network failures** ("Cannot reach the server"), **401** (auto-logout + redirect to login), and **business errors** (the `ProblemDetails.detail`, e.g. "already clocked in"), surfacing a friendly message in each case.

---

## The time-source design

`ITimeProvider.GetUtcNowAsync()` returns both the timestamp **and its provenance** (`AuthoritativeTime`):

1. Calls **timeapi.io** over the resilience-wrapped client above.
2. If the pipeline is exhausted (timeout / open circuit / network error / bad payload), it **never throws** — it falls back to the server clock and tags the result `TimeSource.Fallback`.

That flag is persisted on each entry (`ClockInSource` / `ClockOutSource`) and surfaced in the UI as **Verified** vs **Fallback** badges — so it's always auditable which timestamps were externally verified. **Availability of clock-in outranks perfect provenance, but the trade-off is recorded, not hidden.** Switching providers (e.g. to WorldTimeAPI) is a one-class change behind the interface.

---

## Database integrity

* Timestamps stored as `DateTimeOffset` in **UTC**; timezone is a presentation concern handled in the browser.
* `TimeSource` enums persisted as **readable strings** for auditability.
* The filtered unique index (above) enforces the core invariant at the storage layer.
* Migrations live in `TimeClock.Infrastructure`; the `Api` project is the EF design-time startup project:

```bash
dotnet ef migrations add <Name> --project src/TimeClock.Infrastructure --startup-project src/TimeClock.Api
dotnet ef database update            --project src/TimeClock.Infrastructure --startup-project src/TimeClock.Api

```

---

## Frontend (client)

A polished SPA built with **Vite + React + TypeScript + Tailwind CSS + shadcn/ui** components.

**Features**

* **Auth** — login/register with a single toggling form; JWT persisted in `localStorage`, auto-expiry, 401-triggered logout, protected routes.
* **Dashboard** — a large clock-in/out control, a **live ticking shift timer**, a verified/fallback time badge, and today's hours.
* **History** — filterable table of every clock-in/out with durations and per-action source badges.
* **Daily summary** — a per-day hours bar visualization that demonstrates the cross-midnight splitting end-to-end.

**Structure**

```
client/src/
├── auth/AuthContext.tsx        # JWT state, persistence, 401 handling
├── components/
│   ├── ui/                     # shadcn-style primitives (button, card, input, table, …)
│   ├── AppLayout.tsx           # header + nav shell
│   ├── ProtectedRoute.tsx
│   └── SourceBadge.tsx         # Verified vs Fallback
├── lib/
│   ├── api.ts                  # typed fetch client (token + ProblemDetails + 401)
│   ├── format.ts / dateRange.ts
│   └── utils.ts                # cn()
├── pages/                      # Login, Dashboard, History, Summary
└── App.tsx                     # routes

```

See `client/README.md` for client-specific details.

---

## Testing

```bash
dotnet test

```

**24 tests**, all green:

* **Domain (`TimeEntryTests`)** — open/close transitions and every guard clause (already-closed, clock-out before/equal-to clock-in, missing employee id), duration calculation.
* **Application (`AttendanceServiceTests`)** — clock-in/out orchestration, the already-/not-clocked-in rules, that nothing persists on a rule violation, and that the time source flows through.
* **Application (`DailySummaryCalculatorTests`)** — same-day, **cross-midnight split (2h/6h)**, multi-day (1h/24h/1h), open-entry exclusion, multiple-entries-per-day summation.
* **Infrastructure (`ExternalTimeProviderTests`)** — returns `External` on a valid response, and falls back (`Fallback`) on HTTP errors, network exceptions, and unparseable payloads — via a stubbed `HttpMessageHandler`, no network required.

The frontend type-checks and builds via `cd client && npm run build`.

---

## Design decisions & trade-offs

* **Multi-project Clean Architecture** — separate `.csproj` per layer makes the dependency rule a compile error to violate, not just a convention. The Infrastructure project uses a `FrameworkReference` to ASP.NET Core so it can host Identity/JWT wiring without being a web app.
* **Auto-migrate + seed on startup** — convenient for review/demo; in production you'd run migrations as a separate, gated deployment step.
* **HTTP launch profile for SPA dev** — avoids `UseHttpsRedirection` interfering with cross-origin requests locally; production uses HTTPS.
* **JWT key placement** — Kept in `appsettings.Development.json` strictly to facilitate an unconfigured "plug-and-play" experience for reviewers, while explicitly outlining safer options for live staging.
* **Daily summary split at UTC midnight** — deterministic and matches the UTC storage model. A per-employee/organization timezone could be layered on later without touching storage.
* **`AddIdentityCore` (not `AddIdentity`)** — token API, so cookie-auth schemes are intentionally omitted.
* **Generic login error** — same message for unknown email vs wrong password, to avoid account enumeration.
* **JWT lifetime uses the real server clock**, deliberately separate from the (spoofable/fallback) attendance time source — token validity is a security primitive.

---

## Possible next steps

* Admin/reporting endpoints (per-employee summaries, team totals) gated by the `Admin` role.
* Cache the external time and offset locally via a stopwatch, to avoid an HTTP call on every punch.
* Integration tests with `WebApplicationFactory` against a test database.
* Containerization (`Dockerfile` + `docker-compose` with SQL Server) for one-command setup.
* Structured logging/metrics around fallback and circuit-breaker events.

