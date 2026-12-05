# Production readiness drills

This runbook defines the evidence required before ClassPilot can be promoted to production. It does
not authorize a production deployment, a destructive restore, or enabling the advanced solver. Run
every exercise with synthetic data in staging or in a dedicated isolated restore project.

## Evidence record

Create one private operations record per exercise. Record the environment and project reference,
operator and reviewer, UTC start/end timestamps, source backup timestamp, exact configuration or
image digest, observed result, sanitized log links, follow-up actions, and reviewer approval. Never
copy access tokens, passwords, claim codes, schedule snapshots, internal database identifiers, or
student/teacher data into the record.

Production remains blocked when an exercise has no dated evidence, when its result differs from the
expected state below, or when a corrective action has not been re-tested.

## API perimeter and abuse controls

The browser calls the ASP.NET Core API only. Vercel or reverse-proxy rules must protect the API
origin, not only the frontend origin. Do not mark the perimeter complete until the API receives
request-size, rate-limit, authentication, and tenant-boundary coverage.

Before production:

1. Configure and record ASP.NET authentication rate limits for sign-in, token refresh, and any
   enabled account-recovery endpoint. Keep recovery disabled until its server-side workflow exists.
2. Select a supported perimeter control that actually receives the ASP.NET API traffic. Record the
   provider, domain, rule owner, rollback procedure, log retention, and how the original client risk
   signal is preserved.
3. Enforce request-count, request-byte, and in-flight concurrency limits before traffic reaches the
   ASP.NET API. Preserve the database identity- and tenant-aware backstop.
4. Exclude health checks from expensive endpoint budgets, but never bypass authentication,
   authorization, payload ceilings, or tenant resolution for application requests.
5. Alert on sustained `401`, `403`, `413`, `429`, and `5xx` rates without logging authorization
   headers or request bodies.

Use the database budgets in `docs/threat-model.md` as the upper bound for successful workflow spam.
The perimeter must additionally cover malformed JSON, invalid or expired tokens, unknown API routes,
and requests whose database transaction rolls back. For the two large workflows, reject the complete HTTP
request above the following envelope limits before ASP.NET parses it:

| Workflow                        | Database payload ceiling | Perimeter HTTP-body ceiling |
| ------------------------------- | ------------------------ | --------------------------- |
| `apply_import_job`              | 5 MiB row JSON           | 6 MiB                       |
| `save_generated_schedule`       | 20 MiB entries JSON      | 21 MiB                      |
| Other protected write endpoints | Bounded scalar payloads  | 256 KiB                     |

Treat the HTTP ceilings as protocol allowance, not additional application capacity. Establish
request and concurrency thresholds from staging load tests, document the key used for each rule
(for example IP and a provider-supported client fingerprint), and account for multiple school users
sharing one public IP. Database limits remain keyed by authenticated user and school.

The acceptance exercise must demonstrate all of the following against staging:

- a valid request below each limit reaches the application contract;
- an oversized request receives `413` before a database transaction begins;
- a burst exceeding the configured request budget receives `429` with a stable, non-sensitive body;
- excess concurrent expensive writes are queued briefly or rejected without exhausting database
  connections;
- malformed, invalid-token, and forced-rollback traffic is still limited;
- another tenant cannot obtain a different limit or infer counter state by supplying its UUID;
- disabling or rolling back a bad perimeter rule is rehearsed and independently reviewed.

## Backup and isolated restore drill

Define approved recovery point and recovery time objectives before the drill. Provider backup
retention, logical export frequency, off-site retention, and alerting must be capable of meeting those
objectives; the repository does not invent them.

1. Confirm the source is staging and the target is a new, isolated restore project. Record both
   project references and require a second person to verify them before any restore command.
2. Inventory PostgreSQL backups and take a fresh logical export of roles, application schema, data,
   and EF migration history. Encrypt exported artifacts at rest and record checksums separately.
3. Recreate required extensions and PostgreSQL settings on the isolated target. Revoke unsafe
   default privileges before schema restoration. Restore roles, schema, and data in a single
   transaction with stop-on-error behavior.
4. Reapply the repository EF migrations and server configuration. Logical database backups do not
   restore JWT signing keys, mail-provider secrets, reverse-proxy rules, or worker credentials;
   restore and verify each item from its separately controlled source.
5. Keep outbound email, webhooks, billing integrations, and worker polling disabled on the target.
   Use synthetic identities only.
6. Run the backend test suite against the restored target through an isolated administrative runner.
   Then run tenant/API smoke tests for sign-in, tenant isolation, UUID-only responses, published
   schedule immutability, generation snapshot access, and audit-log append-only guards.
7. Compare sanitized row counts and immutable public UUID samples for critical application tables.
   Do not use internal BIGINT identifiers in the evidence record.
8. Record achieved recovery point and recovery time, destroy the temporary credentials, and remove
   the isolated project only after the reviewer accepts the evidence and artifact-retention decision.

A successful dump is not a successful restore. This gate passes only when the restored application
contracts and security tests pass on the isolated target.

## Advanced-worker staging drills

Keep `VITE_BROWSER_SOLVER_AVAILABLE=false` and `VITE_ADVANCED_SOLVER_AVAILABLE=false` while running these exercises. Use a dedicated synthetic
school, term, one worker-enabled API process with explicit CPU and memory limits. Confirm
that structured logs contain job UUIDs and sanitized event codes only.

| Exercise                | Expected durable result                                                         |
| ----------------------- | ------------------------------------------------------------------------------- |
| User cancellation       | Active solve stops; job becomes `cancelled`; no result can be finalized         |
| Worker termination      | Lease expires; a later worker retries with a new token and attempt number       |
| Heartbeat failure       | Solve stops; retryable failure is recorded; stale completion is rejected        |
| Worker disablement      | A worker-disabled API does not lease jobs; no stale completion is accepted      |
| Malformed snapshot      | Job fails with `invalid_problem_snapshot`; raw snapshot is absent from logs     |
| Unsupported solver kind | Job fails non-retryably with `unsupported_solver_kind`                          |
| Retry exhaustion        | Job becomes `failed` with `lease_attempts_exhausted` after the configured bound |
| Timeout                 | Job becomes `timed_out`, never `infeasible`                                     |
| Feasible completion     | Result is staged; only an authorized user can finalize the validated draft      |
| Worker replica failover | Lease expires; a replacement worker-enabled API can process a new synthetic job |

For every exercise, inspect the database job state, lease token replacement, attempt count, audit
event, browser status, and sanitized worker logs. Repeat cancellation and completion concurrently to
verify that the database's row lock and cancellation precedence win. Do not enable hosted worker
polling until every expected result is observed and alert delivery is tested.

## Final promotion review

The final reviewer must confirm current EF migration status, environment separation, secrets and MFA,
authorization and UUID-only contracts, published immutability, accessibility checks, CSP reporting,
backup evidence, perimeter evidence, worker evidence when enabled, monitoring ownership, incident
contacts, retention rules, and a tested rollback path. Residual items in `docs/security.md` remain
explicit production blockers unless an accountable owner records an approved risk decision.
