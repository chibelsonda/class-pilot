# Deployment

## Environments

Use separate local, staging, and production PostgreSQL databases and ASP.NET environments. Never
reuse production data or service credentials in previews. The browser receives only the Vite
variables documented in `.env.example`; database credentials and JWT signing keys remain server-side.
The API uses 120-minute access tokens with rotating, rolling 30-day refresh sessions by default.
The UI renews access tokens before expiry and retries one protected request after an expiry race.
Keep the access-token lifetime within 5–120 minutes and the refresh-session lifetime within 1–90 days.
Set the backend-only `PasswordReset__PublicOrigin` to the exact HTTPS browser origin in staging and
production. Configure `PasswordReset__Provider=Resend`, the server-side Resend API key, and a
verified `PasswordReset__FromEmail` before inviting real users. The default provider is disabled;
when it remains disabled, the API deliberately does not claim that an email was sent.

## ASP.NET API local development

The backend runs directly on the host with the installed .NET 10 SDK. Docker and Docker Compose are
not required for local development.

1. Create the local `class_scheduler` database and apply the EF Core migration chain:

   `dotnet ef database update --project backend/ClassPilot.Api.csproj --startup-project backend/ClassPilot.Api.csproj`

2. Store the local connection string in .NET user secrets or environment
   variables, never in committed files. For the repository root `.env.local`, set the
   backend-only `CLASSPILOT_DATABASE_URL` variable from `.env.example`, then export that
   variable before starting the API:

   `set -a; source .env.local; set +a; dotnet run --project backend/ClassPilot.Api.csproj`

   Alternatively, use .NET user secrets:

   `dotnet user-secrets --project backend/ClassPilot.Api.csproj set ConnectionStrings:ClassPilot "Host=127.0.0.1;Port=5432;Database=class_scheduler;Username=classpilot_api;Password=..."`

3. Run the API with `dotnet run --project backend/ClassPilot.Api.csproj` and inspect
   `/health/live`, `/health/ready`, and `/swagger` in Development.

### Local password-reset email testing

Mailpit is the local SMTP sink. Development configuration uses `PasswordReset:Provider=Smtp`,
`127.0.0.1:1025`, and the non-delivery sender `no-reply@localhost`. Start it directly with
`./scripts/dev-mailpit.sh`, or use `./scripts/dev-local.sh`, which starts or reuses Mailpit
alongside the API and UI and applies pending EF Core migrations. Set
`APPLY_LOCAL_MIGRATIONS=false` to opt out when needed. Review captured messages at
`http://127.0.0.1:8025`. These settings
must not be copied to staging or production; production continues to use Resend.

Media uploads use `Storage__RootPath` and `Storage__MaxFileSizeBytes` (2 MiB maximum). The local
adapter resolves a relative root from the API process directory and does not serve it as static
content; media is returned only through the authorized tenant-scoped API route. Keep this root on
durable storage and include it in backups. Before production, replace the local adapter with the
approved object-storage implementation and add malware scanning, content-disarm/re-encoding, and
retention/lifecycle controls.

The backend test project uses a separate `classpilot_test` connection string when PostgreSQL
integration tests are enabled. It must never point at staging or production. Run the
opt-in isolation test with `CLASSPILOT_TEST_CONNECTION_STRING` after applying the repository
migrations to the dedicated local test database. The authenticated tenant-boundary test additionally
requires `CLASSPILOT_TEST_TENANT_A_USER_ID`, `CLASSPILOT_TEST_TENANT_A_SCHOOL_UUID`,
`CLASSPILOT_TEST_TENANT_B_USER_ID`, and `CLASSPILOT_TEST_TENANT_B_SCHOOL_UUID`; these must be
synthetic identities with exactly one active school context each. Do not enable
`VITE_BACKEND_SCHOOLS_ENABLED` until both tests and an authenticated tenant smoke test pass in the
target environment. The disposable local verification fixture applies the complete current
repository migration set and the repository seed; it is not a replacement for the dedicated
environment database. For a
CI should run the fixture against a disposable PostgreSQL database and use synthetic identities only.

The grade-level normalization migration backfills catalog records and section references before
removing the old numeric grade columns. Stop the previous API build before applying it and start
the matching API and UI builds afterward. The local dev script applies pending migrations before
starting either process.

The frontend variables include `VITE_AUTH_ENABLED` and `VITE_BACKEND_API_URL`,
`VITE_BACKEND_SCHOOLS_ENABLED`, `VITE_BACKEND_DASHBOARD_ENABLED`, `VITE_BACKEND_RESOURCES_ENABLED`,
`VITE_BACKEND_TEACHERS_ENABLED`, `VITE_BACKEND_PERIODS_ENABLED`, `VITE_BACKEND_READINESS_ENABLED`,
`VITE_BACKEND_SCHEDULING_INPUTS_ENABLED`, `VITE_BACKEND_POLICIES_ENABLED`,
`VITE_BACKEND_GENERATION_JOBS_ENABLED`, `VITE_BACKEND_SCHEDULES_ENABLED`, and
`VITE_BACKEND_SUBSCRIPTIONS_ENABLED`, `VITE_BACKEND_PLATFORM_ENABLED`,
`VITE_BACKEND_MEMBERS_ENABLED`, `VITE_BACKEND_ACADEMIC_CONFIGURATION_ENABLED`,
`VITE_BACKEND_NOTIFICATIONS_ENABLED`, `VITE_BACKEND_SCHOOL_PROFILE_ENABLED`, and
`VITE_BACKEND_TEACHER_PORTAL_ENABLED`, `VITE_BACKEND_SUBSTITUTIONS_ENABLED`, and
`VITE_BACKEND_IMPORTS_ENABLED`. Each feature flag defaults to `false`; enable the relevant flags
only after the corresponding API and authorization tests pass.

## Frontend

Vercel builds with `npm run build` and publishes `ui/dist`. `vercel.json` provides SPA fallback and
baseline headers. Review the CSP whenever adding a payment, email, analytics, or error-reporting
provider.

For a lightweight single-VM deployment on Google Cloud without Docker, use the host-native
systemd/Nginx/PostgreSQL runbook in [Google Cloud VM deployment](google-cloud-vps.md). The script
publishes the API with the installed .NET runtime, serves the compiled UI from Nginx, and keeps the
API bound to loopback.

## Existing Docker stack deployment

For the DigitalOcean deployment that reuses the existing ExamReviewer PostgreSQL, Docker network,
and Caddy containers, run:

`bash scripts/deploy-existing-docker-stack.sh`

The script creates or updates the isolated production role `classpilot_api`, uses the production
database `class_pilot`, applies the EF Core migration chain, builds the API and static UI on the
server, and publishes the UI through the existing Caddy instance. Its default public origin is
`https://class.cyfrintech.com`; create an `A` record for `class.cyfrintech.com` pointing to the VPS
before deployment. It does not transfer local `.env` files or create a second PostgreSQL/Caddy
service. Override `CLASSPILOT_REMOTE` and `CLASSPILOT_PUBLIC_ORIGIN` before running it against
another server.

Run `npm run verify` before invoking the script manually. The VPS bundles the verified UI in a
staging directory and publishes the new index after the build, migrations, and API startup
succeed. Hashed assets from earlier releases remain available to open browser tabs. The deploy
checks the public UI and API readiness URLs before reporting success.

Configure the shared Caddy site for `CLASSPILOT_PUBLIC_ORIGIN` in the infrastructure stack.
Mount `${EXAM_REVIEWER_ROOT}/deploy/landing/class-pilot` as the site's static root and forward
`/api/*` and `/health/*` to `classpilot-api:8080` on `exam-reviewer_default`. Deploying ClassPilot
publishes files into the existing mount. The shared Caddy configuration is managed separately.

Password-reset email delivery uses the existing ExamReviewerPH Resend account on that VPS. The
deployment reads `Email__ResendApiKey` from the detected `exam-reviewer-backend-1` or
`exam-reviewer-api-1` container and writes it only to the root-owned ClassPilot environment file.
The key is not committed, transferred from the developer workstation, printed, or exposed to the
browser. The verified sender is
`no-reply@cyfrintech.com`; that sender must remain verified in Resend.

### Automatic production deployment from GitHub Actions

The `CI` workflow deploys automatically after a push to `main` when both the frontend and database
jobs pass. Pull requests never deploy. Configure these values in the GitHub `production` environment:

- Variables: `CLASSPILOT_REMOTE`, `CLASSPILOT_PUBLIC_ORIGIN`, `CLASSPILOT_REMOTE_ROOT`, and
  `EXAM_REVIEWER_ROOT`.
- Secrets: `CLASSPILOT_DEPLOY_SSH_PRIVATE_KEY` and `CLASSPILOT_DEPLOY_KNOWN_HOSTS`.

The deployment job uses the production environment boundary, serializes deployments, and runs the
same deployment script used for a verified local deployment. If the production environment has
required reviewers configured, GitHub will pause at that approval gate; remove required reviewers
from that environment if completely unattended deployment is desired. Routine deployments preserve
the existing production database password and JWT signing key.

## Invitation delivery

Invitation delivery is not part of the local cutover yet. The backend returns an explicit delivery
state; do not claim an email was sent until a server-side mail provider endpoint is implemented and
tested.

## Notification email delivery

Notification email delivery is pending a server-side mail provider integration. Keep the notification
preference API enabled, but do not schedule a delivery worker until its authentication, idempotency,
retry, and redaction tests exist.

## Platform administration

Apply migration `202612010019` before enabling the `/platform` route for operations staff. Bootstrap the first platform administrator only from a trusted SQL/admin session using an existing authenticated user's UUID; never add a browser-facing bootstrap endpoint. Use a separate operational identity with MFA, review every school-status and billing decision in the append-only audit log, and remove access promptly when duties change.

## Database migration safety

1. Back up and verify restore access.
2. Run EF migrations and database/API tests in an isolated PostgreSQL environment.
3. Rehearse against a recent, sanitized staging copy.
4. Review locks and expected runtime.
5. Deploy during an approved window.
6. Run tenant/API smoke tests.
7. Roll forward with a corrective migration; do not rewrite applied migration history.

No production deployment or destructive migration is authorized by this repository setup.

## Backups and restore

Enable provider backups appropriate to the commercial plan and perform periodic logical exports. A backup is not verified until a restoration drill succeeds in an isolated project. Document recovery point and recovery time objectives before launch.

Follow `docs/production-readiness.md` for the required evidence and PostgreSQL backup/restore caveats,
security verification, and worker staging exercises. Do not restore a logical export over development,
staging, or production as a drill target.

## API perimeter

The browser calls the ASP.NET API only. Put the API behind the staging/production reverse proxy or
load balancer, enforce request-size and rate limits there, and complete the malformed, oversized,
rolled-back, burst, and concurrency exercises in `docs/production-readiness.md`.

## Scheduling worker

The CP-SAT worker is part of the ASP.NET application and uses the local PostgreSQL queue
through EF Core. Set `Scheduling__Worker__Enabled=true` only on an API instance assigned to worker
processing; leave it disabled on API-only replicas. `Scheduling__Worker__LeaseSeconds` accepts
30–300 seconds and `Scheduling__Worker__PollSeconds` accepts 1–60 seconds.

The worker uses skip-locked leases, heartbeats, cancellation, bounded retries, UUID-only snapshots,
independent result validation, and staged-result finalization. Configure process CPU/memory limits,
alert on repeated `heartbeat_failed`, `lease_attempts_exhausted`, or solver failures, and exercise
cancellation, lease expiry, retry exhaustion, malformed snapshots, and feasible-result finalization
in staging before production activation.

Keep `VITE_SERVER_GENERATION_AVAILABLE=false` until the EF migration chain, worker service,
monitoring, and staging smoke tests are in place. Existing deployment configurations can still
use `VITE_ADVANCED_SOLVER_AVAILABLE` as a fallback. The API enforces school roles for all runs
and the effective subscription entitlement for advanced generation.

The scheduling-integrity migration rebuilds resource bookings from existing entries. Validate the
migration against a staging restore first. If existing placements conflict, PostgreSQL rolls back
the migration. Legacy drafts and staged jobs lack an input revision and need regeneration before
they can progress. Published timetables remain readable.
