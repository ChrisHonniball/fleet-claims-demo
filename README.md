# Fleet Claims Demo

[![CI](https://github.com/ChrisHonniball/fleet-claims-demo/actions/workflows/ci.yml/badge.svg)](https://github.com/ChrisHonniball/fleet-claims-demo/actions/workflows/ci.yml)

A small, working accident intake and claims management app for a fleet operator, built on the stack Fleet Response (only deduced from the job posting) uses: **Angular 22, ASP.NET Core (.NET 10), Entity Framework Core and SQL Server**. It is a portfolio piece, not a product. Every vehicle, driver, repair shop and claim in it is fictional.

## Run it on a workstation (one command)

The only prerequisite is Docker.

```bash
docker compose up --build
```

Open **http://localhost:8080**. The first start takes a few minutes while SQL Server and the images download. After that it starts in seconds.

What that command does: starts SQL Server, builds the Angular app, publishes the API, and runs both as a single container. On startup the API applies the EF Core migration and loads the demo data. Stop it with `Ctrl+C`; `docker compose down -v` also deletes the database.

Notes:

- **Apple silicon Macs:** SQL Server only ships an x64 image, so Docker Desktop runs it under emulation. Enable "Use Rosetta for x86/amd64 emulation" in Docker Desktop settings if it is slow or exits at start.
- **Demo credentials:** the SQL Server `sa` password in `docker-compose.yml` is a throwaway value. The database port is bound to `127.0.0.1` only. Set `SA_PASSWORD` to use your own.
- **No Docker?** With the .NET 10 SDK, `dotnet run --project src/FleetClaims.Api` starts the API on http://localhost:5161 with an in-memory database holding the same seed data. For the UI, run the Angular dev server as described under Development.

## What it does

- **Accident intake** (`/claims/new`): a form built with Angular **Signal Forms**. Vehicle, driver, date, location, description, cost estimate. Validation messages appear per field, and the API validates again on the server.
- **Claims dashboard** (`/claims`): every claim as a full-width row, with a status filter (Reported, Assigned, In Repair, Subrogation, Closed) that shows live counts. The filter lives in the URL (`?status=InRepair`), so views can be linked and survive a refresh.
- **Claim detail** (`/claims/:id`): incident facts, vehicle, driver, repair vendor and a status timeline.
- **Assign a repair vendor:** a confirmation modal on the detail page. Confirming moves the claim from Reported to Assigned and records it on the timeline.
- **Workflow rules**, enforced in the domain model and covered by tests:

  ```
  Reported -> Assigned -> In Repair -> Subrogation -> Closed
                                  \------------------^   (In Repair can also go straight to Closed)
  ```

  Subrogation (recovering cost from the other party's insurer) is only available when our driver was **not** at fault. Closed claims are final. Illegal moves return HTTP 409.

## Architecture

```
Browser
  |  Angular 22 SPA (standalone components, signals, router, HttpClient + RxJS)
  v
ASP.NET Core Web API (.NET 10)        <- also serves the built SPA from wwwroot
  |  Controllers -> ClaimService -> Claim aggregate (workflow rules)
  v
EF Core 10  ->  SQL Server 2022 (Docker)     or an in-memory provider when no connection string is set
```

### Backend (`src/FleetClaims.Api`)

- **Domain** (`Domain/`): `Claim` is an aggregate. Status changes only happen through `Claim.AssignVendor` and `Claim.MoveTo`, which consult `ClaimWorkflow` and append to the timeline, so no code path can skip a rule or forget an audit entry. Domain errors are `NotFoundException` and `ConflictException`.
- **Services** (`Services/`): `ClaimService` orchestrates loading, saving and mapping to DTOs. `TimeProvider` is injected, so time is testable.
- **Controllers** (`Controllers/`): thin. They bind, call the service and return DTOs. `[ApiController]` produces `ValidationProblemDetails` for bad input, and `DomainExceptionHandler` (an `IExceptionHandler`) maps domain exceptions to RFC 7807 404 and 409 responses.
- **Contracts** (`Contracts/`): request and response records, separate from entities so the API shape does not leak the schema.
- **Data** (`Data/`): `FleetDbContext` with fluent configuration (string-backed enums, decimal precision, unique VIN and unit number, indexes), the checked-in `InitialCreate` migration, and `SeedData`.
- **Provider switch** (`Program.cs`): SQL Server when `ConnectionStrings:Default` is set, in-memory otherwise. A design-time factory keeps migrations targeted at SQL Server either way.
- **One deployable:** the Dockerfile copies the compiled Angular app into `wwwroot`, so one process serves the UI, the API and `/health`. There is no CORS to configure.

### Frontend (`client`)

- **Standalone components only**, lazy-loaded per route. No NgModules, and zoneless change detection (the Angular default).
- **State is signals.** `computed` derives the filtered rows, per-status counts and open exposure on the dashboard. The status filter is a router query parameter bound to a signal `input()` through `withComponentInputBinding()`.
- **Data access** is `HttpClient` returning RxJS `Observable`s from injectable services (`ClaimsApi`, `LookupsApi`) using `inject()`. Components load them through `rxResource`, which gives loading, error and reload state without hand-written subscriptions. Reference data uses `shareReplay(1)`.
- **Signal Forms** (`@angular/forms/signals`) drive the intake form: a model signal, a schema of validators (`required`, `minLength`, `min`, a custom future-date rule) and a `submission` action, bound in the template with `[formRoot]` and `[formField]`.
- **Accessible modal** built on the native `<dialog>` element, so focus trapping, Esc and the backdrop come from the browser.
- **Tailwind CSS 4** for styling. There is no component library.

## Tests

- **API, xUnit** (`tests/FleetClaims.Api.Tests`, 27 tests): workflow rules as unit tests, plus the HTTP API end to end (routing, validation, EF Core, seed data, 404 and 409 responses).
- **Client, Vitest** (`client/src`, 26 tests): dashboard filtering and counts, intake validation and submit, the detail page and assign flow, the HTTP service, and error handling.

```bash
dotnet test FleetClaims.slnx             # API
cd client && npx ng test --watch=false   # client
```

GitHub Actions (`.github/workflows/ci.yml`) runs both suites, builds the Angular app and builds the Docker image on every push and pull request.

## Development

```bash
# API on http://localhost:5161 (in-memory database, hot reload)
dotnet watch --project src/FleetClaims.Api

# Angular dev server on http://localhost:4200, proxying /api to the API
cd client && npm ci && npm start
```

To work against SQL Server instead, start only the database with `docker compose up db` and run the API with
`ConnectionStrings__Default="Server=localhost;Database=FleetClaims;User Id=sa;Password=Fleet_Demo_2026!;TrustServerCertificate=True"`.

Add a migration after changing the model:

```bash
dotnet ef migrations add <Name> --project src/FleetClaims.Api --output-dir Data/Migrations
```

## Deliberate scope limits

This is a demo, so some production concerns are left out on purpose. A real version would add:

- Authentication and role-based authorization (adjusters, drivers, vendors). The API is open.
- Optimistic concurrency (a `rowversion` column) so two adjusters cannot overwrite each other.
- Paging on the claims list, which currently returns everything.
- File uploads for photos and police reports, and notifications to drivers and vendors.
- Structured logging and metrics beyond the `/health` endpoint.

## Layout

```
client/                       Angular 22 app (Vitest specs sit next to the code)
src/FleetClaims.Api/          ASP.NET Core API, EF Core model, migration, seed data
tests/FleetClaims.Api.Tests/  xUnit tests
Dockerfile                    Builds UI and API into one image
docker-compose.yml            SQL Server plus the app
.github/workflows/ci.yml      CI
```
