# Kinetic Shield

[![CI](https://github.com/Kinetic-Sameer/kinetic-shield/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/Kinetic-Sameer/kinetic-shield/actions/workflows/ci.yml?query=branch%3Amain)
[![Dependency scan](https://github.com/Kinetic-Sameer/kinetic-shield/actions/workflows/dependency-scan.yml/badge.svg?branch=main)](https://github.com/Kinetic-Sameer/kinetic-shield/actions/workflows/dependency-scan.yml?query=branch%3Amain)

**Know your risks. Fix what matters.**

Kinetic Shield is a web app for running repeatable security health checks for small independent shops: cafes, salons, bookshops and small retailers with 1 to 15 staff, a card terminal, an ISP router, a few laptops and shared Wi-Fi.

An auditor works through a guided checklist on site, records every result with evidence, and hands the owner a clear report and a fix plan sorted by priority. Every step is logged, so the audit trail is the core of the product.

## How an audit runs

1. **Client and engagement.** Create the shop, its contact and site, then start an engagement.
2. **Scope and consent.** The owner signs the scope in the app before any test step unlocks.
3. **Asset inventory.** Record each device and service: type, vendor, model, version.
4. **Checklist run.** Work through controls mapped to Cyber Essentials and CIS Controls v8 IG1. Each gets a result, notes and evidence.
5. **Findings.** Each failed control becomes a finding with a severity, the risk in plain words, and a fix.
6. **Report.** A one-page summary score for the owner, then the technical detail, as a web page and a PDF.
7. **Remediation.** The owner marks fixes done; the auditor verifies them.

Audits are configuration review only, with no active scanning of client systems.

## Tech stack

| Layer | Choice |
| --- | --- |
| Front end | React, TypeScript, Vite, Tailwind CSS with shadcn/ui, TanStack Query, React Router, React Hook Form and Zod |
| API | ASP.NET Core on .NET LTS, clean architecture (Api, Application, Domain, Infrastructure) |
| Data | PostgreSQL with EF Core |
| Auth | ASP.NET Core Identity, JWT access tokens, rotating refresh tokens in an HttpOnly cookie |
| Background jobs | .NET hosted service (PDF reports) |
| Testing | xUnit, Testcontainers, Vitest, React Testing Library |
| CI | GitHub Actions with dependency scanning |

## API

The API contract is designed first, as an OpenAPI 3.1 spec in [`docs/api/openapi.yaml`](docs/api/openapi.yaml). See [docs/api](docs/api/README.md) to view it in Swagger UI. In development, the running API lists its own endpoints in [Scalar](http://localhost:5080/scalar), and the web app's typed client is generated from the contract.

## Security of the app itself

Because it is a security product, the app is built to be a showcase: OWASP Top 10 mitigations, security headers, rate-limited login, secrets kept out of the repo, evidence files checked by content and hashed with SHA-256, an append-only audit trail, and strict data isolation between shops. See [SECURITY.md](SECURITY.md).

## Roadmap

The MVP is planned as 5 one-week sprints, one issue per day. Progress is tracked on the [project board](https://github.com/users/Kinetic-Sameer/projects/1) and in the [milestones](https://github.com/Kinetic-Sameer/kinetic-shield/milestones).

| Sprint | Dates | Goal |
| --- | --- | --- |
| 1. Foundations | 21 to 27 Dec 2026 | API, database, React shell, CI, typed API client |
| 2. Auth and clients | 28 Dec to 3 Jan | JWT and refresh tokens, client management |
| 3. Sites, assets and templates | 4 to 10 Jan | Assets, the seeded checklist template, audit trail |
| 4. Running an audit | 11 to 17 Jan | Scope sign-off, checklist wizard, evidence upload |
| 5. Findings, report and owner portal | 18 to 24 Jan | Findings, PDF report, owner fix plan, v0.1.0 |

After the MVP: AI fix recommendations and a chat assistant grounded in the shop's own audit, then vulnerability monitoring of shop assets against NVD and CISA KEV.

## Running locally

### Everything in Docker

You need [Docker](https://docs.docker.com/get-started/get-docker/) with Compose. No secret is stored in the repo, so generate them into `.env`, which Git ignores:

```bash
echo "POSTGRES_PASSWORD=$(openssl rand -hex 24)" > .env
echo "JWT_SIGNING_KEY=$(openssl rand -base64 32)" >> .env
echo "SEED_AUDITOR_PASSWORD=$(openssl rand -hex 16)" >> .env
docker compose up --build
curl http://localhost:5080/health
# {"status":"Healthy","checks":{"database":"Healthy","self":"Healthy"}}
```

`docker compose down` stops both services and keeps the data in the `postgres-data` volume. PostgreSQL only reads the password when it first creates that volume, so to change the password, run `docker compose down --volumes` first. That deletes the local database.

### API from your editor, database in Docker

You also need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). Create `.env` as above, then copy the values into [user secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets), which live in your user profile and not in the repo:

```bash
docker compose up -d db
source .env
dotnet user-secrets set "ConnectionStrings:Database" \
  "Host=localhost;Database=kinetic_shield;Username=kinetic_shield;Password=$POSTGRES_PASSWORD" \
  --project src/KineticShield.Api
dotnet user-secrets set "Jwt:SigningKey" "$JWT_SIGNING_KEY" --project src/KineticShield.Api
dotnet user-secrets set "SeedAuditor:Password" "$SEED_AUDITOR_PASSWORD" --project src/KineticShield.Api
dotnet run --project src/KineticShield.Api
```

Both setups use port 5080, so stop the `api` container before running the API yourself.

### The development account

In development, the API adds one auditor at startup: `auditor@example.com`, with the password from `SEED_AUDITOR_PASSWORD` or `SeedAuditor:Password`. Without a password it adds no account. It never changes an account that already exists, so a new password only takes effect on a new database.

Passwords need at least 15 characters and have no other rules, following [NIST SP 800-63B-4](https://pages.nist.gov/800-63-4/sp800-63b.html) for sign-in with a password alone.

### Signing in

`POST /api/v1/auth/login` swaps an email and password for a JWT access token that lasts 15 minutes, and sets a refresh token in the `ks_refresh` cookie:

```bash
source .env
curl http://localhost:5080/api/v1/auth/login --json \
  "{\"email\":\"auditor@example.com\",\"password\":\"$SEED_AUDITOR_PASSWORD\"}"
```

`POST /api/v1/auth/refresh` swaps that cookie for a new access token and a new cookie, and `POST /api/v1/auth/logout` ends the session. A refresh token works once. If an old one is used again, it may have been stolen, so the whole session ends and the user signs in again. That also happens 14 days after signing in, however often the session was refreshed.

The cookie is `Secure`. Chrome and Firefox accept that on `http://localhost`, but Safari [does not yet](https://bugs.webkit.org/show_bug.cgi?id=232088), so use another browser for local development.

The API will not start without a signing key of at least 32 bytes. Changing the key makes every token issued before it invalid.

After 5 login attempts in a minute, an IP address gets a 429 until the minute is over. Successful logins count too.

### Access and browser security

Every endpoint needs a signed-in user unless it says `AllowAnonymous()`. To limit one to a role, add `RequireAuthorization(Roles.Auditor)`. Roles do not include each other, so an Admin who runs audits needs the Auditor role too.

Browsers on other origins cannot call the API. The web app does not need to, because it is served from the same origin. To allow an origin, set `Cors__AllowedOrigins__0=https://app.example.com`. Wildcards are refused.

### Web app

You need [Node.js 24](https://nodejs.org/en/download). Start the API first, in either of the ways above. The dev server passes requests for `/api` on to it:

```bash
cd web
npm ci
npm run dev
# http://localhost:5173
```

Sign in with the [development account](#the-development-account). The access token is only kept in memory, so after a reload the app uses the refresh cookie to get a new one. It also does that a minute before the token expires, and when the API answers 401.

`npm run lint` checks the code with ESLint and Prettier, `npm run format` fixes the formatting, and `npm test` runs the Vitest tests.

Components in `web/src/components/ui` follow [shadcn/ui](https://ui.shadcn.com): their source lives in this repo, so change them directly. Colours for light and dark mode are variables in `web/src/index.css`.

### Database changes

EF Core migrations describe every schema change. In development the API applies them at startup; in any other environment it leaves the database alone. The first start on an empty database logs one `Failed executing DbCommand` error, because EF Core looks for its migration history table before creating it. That is expected. After changing an entity, add a migration (this needs the user secrets from the step above):

```bash
dotnet tool restore
dotnet ef migrations add <Name> \
  --project src/KineticShield.Infrastructure \
  --startup-project src/KineticShield.Api \
  --output-dir Persistence/Migrations
```

### Logs

The API logs one JSON object per line. Every line written during a request has a `RequestId`, and `@tr` holds the trace ID, which is also the middle part of the `traceId` in an error response. To find the logs behind an error:

```bash
docker compose logs api --no-log-prefix | grep <trace id>
```

### Tests

```bash
dotnet test
```

Docker must be running: the API tests start their own throwaway PostgreSQL container.

### Solution layout

```
src/
  KineticShield.Domain           entities and business rules, no dependencies
  KineticShield.Application      use cases, depends on Domain
  KineticShield.Infrastructure   database and outside services, depends on Application
  KineticShield.Api              ASP.NET Core host, depends on Application and Infrastructure
tests/
  KineticShield.Api.Tests            in-memory HTTP tests with WebApplicationFactory
  KineticShield.Architecture.Tests   fail the build if a layer points the wrong way
web/
  src/api                  typed API client, generated from docs/api/openapi.yaml
  src/auth                 the session, login redirects and silent refresh
  src/routes.tsx           every page and its path
  src/components/layout    the shared frame around the pages
  src/components/ui        buttons, panels and other building blocks
  src/pages                one file per page
```

## Changelog

- **Day 0:** Repo, README, licence, security policy, sprint plan.
- **Day 0:** Design-first OpenAPI 3.1 spec for the MVP API, with a Swagger UI viewer and a lint check in CI.
- **Day 1:** .NET 10 solution with clean architecture layers, `GET /health`, architecture tests and a build-and-test workflow.
- **Day 2:** PostgreSQL and the API in Docker Compose, a database check in `/health`, and connection strings kept out of the repo.
- **Day 3:** EF Core with a first migration that applies at startup in development, JSON logs with a request ID, and Problem Details for errors.
- **Day 4:** React app shell in TypeScript with a responsive layout, navigation, light and dark mode, linting and Vitest tests.
- **Day 5:** CI builds and tests the API and the web app, a dependency scan fails on high or critical vulnerabilities, and Dependabot proposes updates weekly.
- **Day 6:** The API publishes its OpenAPI document with the Scalar UI in development, and the web app calls `/health` through a typed client generated from the contract.
- **Day 7:** Users and the Admin, Auditor and Owner roles with ASP.NET Core Identity, a length-based password policy, and a development auditor whose password comes from user secrets.
- **Day 8:** `POST /auth/login` returns a signed JWT access token that lasts 15 minutes, and answers an unknown email and a wrong password in the same way.
- **Day 9:** Refresh tokens that work once, stored as hashes and sent in an HttpOnly cookie, with `POST /auth/refresh`, `POST /auth/logout`, and the whole session revoked when an old token is reused.
- **Day 10:** A policy for each role, endpoints closed to anonymous callers by default, 5 login attempts a minute per IP address, security headers, and CORS that allows no other origin unless it is listed.
- **Day 11:** Login page, pages that need a signed-in user, and sign-out in the web app, with the access token kept in memory and refreshed silently.

## Licence

[MIT](LICENSE)
