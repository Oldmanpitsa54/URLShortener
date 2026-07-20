# URL Shortener

A simplified bit.ly-style REST API for shortening URLs with click analytics, built with ASP.NET Core (.NET 10) and EF Core + SQLite.

Built as a timeboxed (2-3 hours) coding challenge for a job application.

## Features

- `POST /api/links` — create a short link (long URL, optional custom slug, optional expiry date)
- `GET /api/links/{slug}` — get link metadata
- `GET /api/links/{slug}/stats` — get click statistics: total clicks, clicks per day, top referrers, top user agents
- `DELETE /api/links/{slug}` — deactivate a link (soft delete, idempotent)
- `GET /{slug}` — redirect to the long URL and log the click (timestamp, referrer, user-agent)

## Tech stack

- ASP.NET Core Web API (.NET 10, latest LTS)
- EF Core + SQLite
- xUnit for tests
- Swagger UI (`/swagger`) for interactive API exploration in Development

## Architecture

Single project, layered by folders (not a multi-project "Clean Architecture" split) — enough separation of concerns without spending the timebox on project-reference plumbing:

```
UrlShortener.API/
├── Program.cs
├── Controllers/        LinksController (REST API), RedirectController (GET /{slug})
├── Domain/
│   ├── Entities/        Link, Click — persistence-agnostic POCOs with small behaviors
│   │                    (Link.IsExpired(), Link.Deactivate())
│   ├── Exceptions/       Domain exceptions mapped centrally to HTTP status codes
│   ├── IClock / SystemClock   Time abstraction for deterministic tests
│   └── ReservedSlugs.cs  Slugs that can't be used as a custom slug (api, admin, ...)
├── Services/            LinkService, ClickTrackingService, StatsService
├── Data/                AppDbContext (EF Core mapping, unique index on Slug)
├── Dtos/                Request/response contracts, decoupled from domain entities
└── Middleware/          ExceptionHandlingMiddleware — maps domain exceptions to HTTP responses

UrlShortener.Tests/
├── Domain/              LinkTests, SlugGeneratorTests
├── Services/            LinkServiceTests, StatsServiceTests
└── TestHelpers/         FakeClock, SqliteInMemoryDbContextFactory, QueueSlugGenerator
```

Controllers stay thin: parse the request, call a service, map the result to a DTO. All business rules live in the service layer.

## Key design decisions and trade-offs

| Area | Decision | Why |
|---|---|---|
| Persistence | SQLite + EF Core | Familiar relational stack; real SQL aggregations for stats instead of hand-rolled counters |
| Slug generation | Random 6-7 character string + retry on collision | Unpredictability (asked for explicitly in the brief); `RandomNumberGenerator` used instead of `System.Random` — cryptographically strong and thread-safe out of the box |
| Click tracking | Synchronous | Simplest correct implementation under the timebox. An async version (in-memory queue via `System.Threading.Channels` + a `BackgroundService`) would remove the redirect-path latency and DB write from the hot path — see "With more time" below |
| Stats storage | Raw `Clicks` rows + on-the-fly SQL aggregation (`GROUP BY`) | Simple and flexible at this scale. Would need denormalization/materialized counters at high click volume — see "With more time" |
| Slug collision handling | Unique DB constraint + catch-and-retry (never check-then-insert) | Check-then-insert has a real race condition under concurrent requests: two requests can both pass the "is it free?" check before either commits. A unique index is the only mechanism that gives *up-to-date, always-correct* results here. `LinkService.CreateAsync` also verifies the caught `DbUpdateException` really is a unique-constraint violation (SQLite extended error code 2067) and not some other, real bug being silently retried |
| Redirect status code | `302 Found` (not `301`) | `301` is cached aggressively by browsers, which would break deactivation and click tracking on subsequent visits — the browser would never hit the server again |
| Error codes | `404 Not Found` for a slug that never existed; `410 Gone` for expired/deactivated (distinguished by a `reason` field in the JSON body: `"expired"` or `"deactivated"`) | 404 means "never existed", 410 means "existed, intentionally gone" — different, useful information for a client |
| `IsActive` vs expiry priority | If a link is both deactivated *and* expired, the reported reason is `"deactivated"` | Deactivation is a deliberate action; expiry is a passive consequence of time. When both are true, the deliberate action is the more meaningful reason to report |
| Validation | DataAnnotations for format (`[Url]`, `[MaxLength]`, ...) on DTOs; manual domain validation (reserved slugs, uniqueness) in the service layer | Business rules belong in the domain, not the HTTP layer |
| Architecture | Single project, layered by folders | Separation of concerns without spending timebox budget on multi-project wiring |
| Error response format | `404`/`409`/`410`/`500` all share one JSON shape (`{"message": "...", "reason": "..."}`), while `400` (DataAnnotations validation failures) returns ASP.NET Core's built-in `ValidationProblemDetails` | `[ApiController]`'s automatic model validation short-circuits *before* the request reaches any controller code or domain exception — it never becomes a .NET exception our `ExceptionHandlingMiddleware` could catch, so unifying it would need a separate `ApiBehaviorOptions.InvalidModelStateResponseFactory` override. Left as the framework default deliberately: it's a well-known, standard (RFC 9457) shape that any ASP.NET Core-familiar reviewer will recognize immediately |
| Validation error code: `400`, not `422` | Malformed request bodies (e.g. an invalid `long_url`) return `400 Bad Request` | This is ASP.NET Core's automatic `[ApiController]` behavior for DataAnnotations failures — using `422 Unprocessable Entity` instead would require overriding `ApiBehaviorOptions.InvalidModelStateResponseFactory`. `400` is the more universally recognized code for "the request body itself is malformed" |
| Slug conflict code: `409`, not `422`/`400` | Both an already-taken custom slug *and* a reserved-word custom slug (`api`, `admin`, ...) return `409 Conflict` | Both cases are semantically the same from the client's point of view — "this specific slug can't be used" — so they're modeled as one conflict code rather than splitting hairs between `409`/`422`/`400` for what is, functionally, one kind of problem |
| Database schema: EF Core migrations | A single migration (`InitialCreate`) manages the SQLite schema, rather than `Database.EnsureCreated()` | The schema here is intentionally minimal (two tables, one migration) — this is the standard, idiomatic way to manage schema in an EF Core project, not the kind of multi-migration schema-evolution complexity that would be overkill for a 2-3 hour exercise |

## Running the API

```
dotnet run --project URLShortener.API
```

The database (`urlshortener.db`, SQLite) and schema are created automatically via EF Core migrations on first run against a fresh clone — or run manually:

```
dotnet ef database update --project URLShortener.API
```

Then open `http://localhost:5276/swagger` (or the HTTPS profile's port) for the interactive Swagger UI.

## Running the tests

```
dotnet test
```

27 tests covering domain logic (`Link.IsExpired`, slug generator invariants) and service-layer behavior (creation, collision retry, not-found/gone handling, deactivation idempotency, stats aggregation). Service tests run against a real SQLite database (`:memory:`), not EF Core's InMemory provider — the collision-retry logic specifically depends on a real `UNIQUE` constraint violation being thrown, which the InMemory provider doesn't enforce.

## Known gaps and scope decisions

- The `stats` response doesn't echo the link's `slug` back in the body — the caller already has it (it's in the request URL), so it felt redundant, but it is a minor deviation from a fully self-descriptive response.
- Invalid-URL rejection (`[Url]` on `CreateLinkRequest.LongUrl`) is verified manually (via Swagger) rather than by an automated test — that specific validation path is entirely ASP.NET Core's built-in DataAnnotations behavior, not custom logic, so the test would mostly be exercising the framework rather than our code.
- Logging is limited to unhandled exceptions in `ExceptionHandlingMiddleware` (via `ILogger`) — there's no structured logging of business events (link created, link deactivated, click tracked, etc.).
- No health-check endpoint — listed as a bonus in the brief, not implemented here.

## With more time

- **Async click tracking**: move click logging off the redirect request's hot path via an in-memory `Channel<T>` + a `BackgroundService` that batches writes to the database.
- **Denormalized/materialized stats**: at high click volume, on-the-fly `GROUP BY` queries over the raw `Clicks` table will get slower; a background job maintaining precomputed daily/referrer counters would keep `GET .../stats` fast regardless of history size.
- **PostgreSQL instead of SQLite**: SQLite is great for a timeboxed exercise (zero setup, file-based), but a real deployment would want PostgreSQL for proper concurrent-write scalability and richer SQL features.
- **Rate limiting** on link creation and the redirect endpoint, to prevent abuse.
- **Unify the `400` response shape** with the rest of the API's error format (see the table above) via `ApiBehaviorOptions.InvalidModelStateResponseFactory`.
- **Background sweep for expired links** — currently expiry is checked lazily on each request (always exactly correct, no wasted work on links nobody visits); a periodic sweep would only make sense if something other than request-time checks needed to know a link's expired status (e.g., a dashboard of "expired but not yet cleaned up" links).
