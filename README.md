# Kinetic Shield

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
| Front end | React, TypeScript, Vite, TanStack Query, React Router, React Hook Form and Zod |
| API | ASP.NET Core on .NET LTS, clean architecture (Api, Application, Domain, Infrastructure) |
| Data | PostgreSQL with EF Core |
| Auth | ASP.NET Core Identity, JWT access tokens, rotating refresh tokens in an HttpOnly cookie |
| Background jobs | .NET hosted service (PDF reports) |
| Testing | xUnit, Testcontainers, Vitest, React Testing Library |
| CI | GitHub Actions with dependency scanning |

## API

The API contract is designed first, as an OpenAPI 3.1 spec in [`docs/api/openapi.yaml`](docs/api/openapi.yaml). See [docs/api](docs/api/README.md) to view it in Swagger UI.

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

Setup instructions arrive in sprint 1.

## Changelog

- **Day 0:** Repo, README, licence, security policy, sprint plan.
- **Day 0:** Design-first OpenAPI 3.1 spec for the MVP API, with a Swagger UI viewer and a lint check in CI.

## Licence

[MIT](LICENSE)
