# Security model

## Primary threats

- Broken object-level authorization using another school's valid UUID.
- Leakage of BIGINT identifiers through responses, errors, logs, or exports.
- Cross-tenant foreign-key substitution and privilege escalation.
- Schedule collisions, stale concurrent edits, and generation-job replay.
- Spreadsheet formula injection, malicious uploads, credential exposure, and expensive solver abuse.

## Current controls

- Only the ASP.NET API is browser-exposed; raw EF entities and database tables are never browser
  contracts.
- The API verifies the authenticated subject, active membership, tenant ownership, and granular
  permissions before every protected read or write.
- Services resolve every public UUID within the active tenant and return explicit UUID-only DTOs.
- Tenant-scoped foreign keys, unique constraints, and immutable public UUID configuration protect
  relationships and identities at the database boundary.
- EF Core transactions, row locks, optimistic revisions, and audit records protect schedule edits,
  review transitions, publication, imports, and billing intent.
- Published schedules are immutable. Operational substitutions are stored as separate approved
  exceptions rather than mutating the published timetable.
- Scheduling jobs use expiring leases, heartbeats, cancellation, bounded retries, immutable
  snapshots, independent result validation, and sanitized failure states.
- Invitation claims are high-entropy, single-use, expiring values; only hashes and audited delivery
  outcomes are persisted.
- Imports, reports, and exports validate bounded input and neutralize spreadsheet formula content.
- CSP, secure response headers, authentication rate limits, request-size limits, and health checks
  are configured at the application boundary.
- Refresh tokens are rotated server-side and delivered only in `HttpOnly`, `SameSite=Lax` cookies;
  access tokens remain in memory and are never persisted in browser storage.
- Logs omit credentials, tokens, snapshots, result entries, claim codes, recipient addresses, and
  internal database identifiers.
- Password reset requests use single-use, 60-minute tokens stored only as SHA-256 hashes. Reset
  requests revoke every existing refresh session, and audit records contain only the action and
  public user UUID.

## Password reset delivery

Production password-reset mail is sent through the existing Resend account used by ExamReviewerPH.
The deployment reuses the server-side `Email__ResendApiKey` without exposing its value to source
control, GitHub Actions logs, API responses, or the browser. The sender identity must remain a
verified Resend domain address.

The API requires `PasswordReset__PublicOrigin` in every deployed environment. It must be the
validated browser origin used for the UI, such as `https://class.example`; the reset URL is never
derived from the incoming request `Host` header. The Resend sender uses the shared ClassPilot
transactional email template, which renders both accessible HTML and plain text and HTML-encodes
dynamic content before sending. The default provider is intentionally disabled in local and test
configuration; when disabled, it does not log or claim delivery. Development and test infrastructure
may replace the provider with a controlled capturing sender; never log reset URLs or raw tokens.

## Required hardening

Before production, complete backup restoration, gateway/WAF limits, worker cancellation and failover
drills, credential rotation, mail-provider verification, upload-malware policy, incident ownership,
audit retention, and an external tenant-isolation assessment. These remain deployment gates and are
not represented as complete by the local test suite.
