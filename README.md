# ClassPilot — DepEd-oriented class scheduling

ClassPilot is a production-oriented foundation for a multi-tenant Philippine high-school scheduling SaaS. The current release delivers the application shell, an independently testable browser scheduling engine, an interactive generated timetable, and a secured ASP.NET Core/EF Core API backed by local PostgreSQL. It does **not** claim to be a complete commercial product or an officially certified DepEd system.

## Current capabilities

- Vue 3, strict TypeScript, Vite, Tailwind CSS, Headless UI, Pinia, Vue Query, VeeValidate, and Zod foundation. A small public-API adapter integrates Zod 4 with VeeValidate while its upstream adapter remains pinned to vulnerable Zod 3.
- Responsive and accessible dashboard shell with dark mode.
- Email/password authentication, session restoration, transactional school onboarding, tenant switching, and manual single-use invitation codes.
- Tenant-aware teacher search, pagination, create, update, archive, and department selection.
- Server-side CP-SAT generation, timetable editing, review, and publication for configured school deployments.
- Pure TypeScript development fixture solver in a Web Worker with deterministic seeds, MRV search, pruning, locked-entry support, progress events, termination, best-result tracking, and independent result validation.
- Half-open interval collision detection for teachers, sections, and rooms.
- ASP.NET Core API with EF Core migrations and local PostgreSQL persistence.
- BIGINT internal identifiers and immutable public UUIDs.
- Tenant-scoped foreign keys, service authorization, audit records, UUID-only DTOs, and resource-booking exclusion constraints.
- Synthetic two-school seed data and browser fixture; no real personal information.
- Vitest, Vue Test Utils, Playwright, xUnit, ESLint, Prettier, and GitHub Actions configuration.

See [the implementation plan](docs/implementation-plan.md) for completed and remaining scope.

## Requirements

- Node.js 22.22.2+ (or 24.15+)
- npm 10+
- PostgreSQL 18+ and the .NET 10 SDK

## Local setup

```bash
npm install
cp .env.example .env.local
dotnet ef database update --project backend --startup-project backend
./scripts/dev-local.sh
```

The launcher sources `.env.local`, applies pending local EF Core migrations, starts the API on `http://localhost:5080`, starts Vite on
`http://localhost:5173` (or the next available port), configures API CORS for that UI origin, and
starts or reuses the installed Mailpit instance on SMTP `127.0.0.1:1025` and
`http://127.0.0.1:8025`, then stops the processes it started together with Ctrl+C. Override the local ports with `CLASS_PILOT_API_URL`,
`VITE_HOST`, and `VITE_PORT`, or set `VITE_ORIGIN` when accessing the UI through a custom hostname.

Set the local PostgreSQL connection string in `CLASSPILOT_DATABASE_URL`. Never place a database password, payment secret, or worker credential in a `VITE_` variable.

Password-reset emails use the local `Smtp` provider in Development and are captured by Mailpit;
they are not sent to real recipients. Open `http://127.0.0.1:8025` to inspect messages. To run
Mailpit separately, use `./scripts/dev-mailpit.sh`.

## Checks

```bash
npm run verify
```

`npm run verify` runs type checking, ESLint, formatting validation, dependency auditing,
unit tests, the production build, and Playwright E2E tests. Playwright browsers must be
installed separately with `npx playwright install --with-deps chromium` in a suitable
development or CI environment.

The repository installs a native Git `pre-push` hook through `npm install`/`npm ci`. It
runs the same frontend verification before a push. Set `SKIP_PRE_PUSH_CHECKS=true` only
for an intentional emergency bypass; CI remains required for pull requests and pushes
to `main` or `develop`.

## Database and API

The ASP.NET API exposes UUID-only DTOs, authenticates every protected request, verifies tenant ownership, and persists through EF Core entities. Application tables live in PostgreSQL schemas managed by the EF migration chain.

Apply EF migrations with `dotnet ef database update --project backend --startup-project backend`. Do not run destructive reset commands against a shared database. Production migrations require a backup, review, rehearsal, and explicit authorization.

## Deployment

The frontend lives under `ui/` and is configured for Vercel SPA routing and security headers in `vercel.json`. Configure the public variables from `.env.example`, use `npm run build`, and serve `ui/dist/`. Host the ASP.NET API and PostgreSQL database separately. See [deployment guidance](docs/deployment.md) or the [Google Cloud VM runbook](docs/google-cloud-vps.md) for a host-native deployment without Docker.

## Policy disclaimer

The bundled curriculum-related data is synthetic and unverified. Schools must validate curriculum templates and workload profiles against current official DepEd issuances before operational use. See [DepEd policy notes](docs/deped-policies.md).
