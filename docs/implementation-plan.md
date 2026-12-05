# Implementation plan and status

Updated 2026-12-04.

## Completed foundation

- Vue 3, strict TypeScript, Vite, Tailwind, Headless UI, Pinia, Vue Query, VeeValidate, and Zod.
- Accessible responsive application shell with keyboard navigation, focus management, reduced-motion
  support, and recoverable form errors.
- Framework-independent browser scheduling engine with worker isolation, deterministic solving,
  cancellation, progress reporting, and independent result validation.
- ASP.NET Core/.NET 10 API with centralized responses, validation, authentication, CORS, health
  checks, Swagger in development, rate limiting, and sanitized errors.
- EF Core migrations for local PostgreSQL with feature-based entities, persistence configurations,
  transactional services, audit records, tenant ownership checks, and UUID-only DTOs.
- Synthetic two-school PostgreSQL integration fixture and backend boundary, workflow, and worker
  coverage.

## Migrated backend feature slices

The backend contains entity-based feature folders for authentication, schools, members, resources,
academic periods, academic configuration, scheduling inputs, scheduling policies, schedules,
scheduling jobs, subscriptions, notifications, school profiles, teacher portal, substitutions,
imports, and platform administration.

Each feature follows the same boundary:

1. The controller validates the HTTP contract and authenticated subject.
2. The service resolves public UUIDs inside the active school tenant.
3. EF Core persists internal BIGINT relationships transactionally.
4. The response maps to an explicit public DTO without internal identifiers.

## Scheduling worker

Advanced generation runs inside the ASP.NET process through the .NET OR-Tools CP-SAT worker. It
leases jobs from PostgreSQL, validates UUID-only snapshots, renews leases, propagates cancellation,
distinguishes timeout from infeasibility, independently validates complete results, and stages only
authorized UUID-based results. Worker activation remains explicit through
`Scheduling__Worker__Enabled=true`.

## Verification completed

- Backend tests: 48 passing.
- UI unit tests: 327 passing.
- Playwright workflows: 4 passing.
- TypeScript typecheck, ESLint, formatting, and production build passing.
- Python scheduling worker and its CI/deployment artifacts removed.
- CI now provisions PostgreSQL directly, applies EF migrations, loads the synthetic fixture, and
  runs the backend suite.

## Remaining operational work

- Run authenticated local and staging smoke tests against a managed PostgreSQL environment.
- Enable advanced generation only after worker resource limits, monitoring, cancellation, retry, and
  failure drills are completed.
- Add and test server-side storage and mail-provider endpoints before enabling those integrations.
- Complete backup/restore rehearsal, deployment rollback rehearsal, and production security review.

These are deployment and operational-readiness tasks; they are not represented as completed by the
local test suite.
