# Threat model

## Scope and trust boundaries

ClassPilot is a multi-tenant scheduling SaaS. The browser is untrusted, the ASP.NET Core API
establishes and authorizes identity, and PostgreSQL tables are server-only. The hosted generation
worker runs inside the API process and receives only immutable UUID-only job snapshots. Email and
future payment providers are external systems whose callbacks and credentials must remain server-side.

The highest-value assets are tenant isolation, Auth identities and roles, unpublished and published
schedules, teacher/member personal data, invitation claims, billing intent, solver snapshots and
results, audit history, and availability of expensive import/generation paths.

## Attacker capabilities

The model assumes an anonymous caller, an authenticated user with no school membership, a suspended
member, a low-privilege member, a malicious administrator of one tenant, a caller holding valid UUIDs
from another tenant, a replaying client, a compromised worker identity, and an automated caller able
to send concurrent or oversized requests. It does not assume the database superuser, hosting control
plane, or server-only provider credentials are compromised.

## Threats and controls

| Threat                                    | Server-side controls                                                                                                                     | Residual work                                           |
| ----------------------------------------- | ---------------------------------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------- |
| Cross-tenant UUID substitution            | UUID resolution inside authorized EF Core services, composite tenant foreign keys, authenticated adversarial tests                       | External penetration test                               |
| Internal BIGINT disclosure                | Explicit ASP.NET DTOs, UUID-only browser/worker contracts, staged JSON key guards                                                        | Continuous contract review                              |
| Role or membership escalation             | Non-platform school roles, granular permissions, self/final-admin guards, separate platform-administrator records                        | MFA and time-bounded support access                     |
| Published schedule mutation               | Status transition checks, immutable published/archived triggers, transactional bookings and exception records                            | Restore drill and operational runbook                   |
| Stale/concurrent schedule edits           | Expected revisions, row/advisory locks, atomic move/swap/undo/redo, independent validation                                               | Load and contention testing                             |
| Invitation abuse or claim leakage         | High-entropy hash-only claims, email binding, expiry, single use, delivery retry/attempt limits, URL fragments                           | Gateway limits and provider delivery monitoring         |
| Notification email replay or leakage      | Opt-in transactional outbox, service-only UUID leases, expiring claims, bounded retries, provider idempotency keys, aggregate logs       | Provider smoke test and delivery monitoring             |
| Bulk import or solver resource exhaustion | Row/meeting bounds, entitlement checks, one active advanced job per term, bounded retries/timeouts, API rate limits and payload ceilings | Gateway/WAF byte and request limits; load test          |
| Worker replay or result tampering         | Expiring lease tokens, heartbeats, skip-locked claims, immutable snapshots, UUID-only validation, sanitized failure states               | Staging failure drills and credential rotation runbook  |
| Billing-intent abuse                      | Permission checks, one pending request per school, audited decisions, API rate limits                                                    | Signed/idempotent webhook design before online payments |
| Stored/exported content injection         | Zod and server validation, spreadsheet formula neutralization, escaped report formats, bounded text                                      | CSP reporting and upload malware policy                 |
| Audit deletion or mutation                | Append-only database guards and no ordinary write path                                                                                   | Retention policy and export/restore verification        |

## Database abuse budgets

API rate-limit middleware and transactional service guards bound high-risk workflow volume. Callers
cannot inspect or reset server-side counters.

| Action                       | Scope              | Budget                                                    |
| ---------------------------- | ------------------ | --------------------------------------------------------- |
| Tenant creation/onboarding   | Authenticated user | 3 per 24 hours                                            |
| School invitation creation   | Auth user + school | 20 per hour                                               |
| Bulk import                  | Auth user + school | 5 per 15 minutes, maximum 5 MiB payload                   |
| Browser schedule persistence | Auth user + school | 10 per hour, maximum 20 MiB entries and 64 KiB metadata   |
| Teacher absence submission   | Auth user + school | 10 per hour                                               |
| Billing change request       | Auth user + school | 5 per 24 hours                                            |
| Advanced generation enqueue  | Auth user + school | 10 per hour, plus idempotency and one active job per term |

Counters commit only with successful endpoint transactions. This prevents persistent resource and
workflow spam but is not a DDoS boundary: authentication floods, malformed calls, and requests that
roll back must also be constrained at the CDN/API gateway by identity, IP risk, request bytes, and
concurrency. Rate-limit responses intentionally use stable `429` semantics without disclosing
counter state.

## Required production exercises

Before production, verify backup restoration into an isolated project, rotate a worker identity,
exercise lease expiry/cancellation/retry/dead-letter paths in staging, configure gateway limits and
CSP reporting, document incident ownership and audit retention, and perform an external tenant-
isolation and authorization assessment.
