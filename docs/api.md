# Public API contracts

## Rules

All entity parameters and returned references are UUIDs. Numeric values may represent counts, minutes, versions, and pagination totals, but never internal record identities. Frontend DTOs must not mirror `app` table rows.

For each mutation, the ASP.NET service and EF Core transaction:

1. verifies the authenticated JWT subject;
2. resolves the school UUID;
3. checks active membership and granular permission;
4. resolves related UUIDs inside that school;
5. writes via EF Core using internal BIGINT keys;
6. records an audit event;
7. returns explicit public columns.

## ASP.NET migration contracts

The first HTTP contract is served by the .NET 10 API under `/api/v1`:

- `POST /api/v1/auth/forgot-password` accepts an email and always returns the same generic success
  envelope for well-formed, unknown, and malformed email values. It never returns a reset token or
  account identifier. `POST /api/v1/auth/reset-password` accepts the in-memory URL token, a new
  password, and confirmation; the token is single-use and expires after 60 minutes. Successful
  resets revoke all refresh sessions and return no session or token data.

- `GET /api/v1/schools` requires a ClassPilot JWT with a UUID `sub` and the `authenticated`
  role. It returns `{ "success": true, "data": [...] }` using the same public school-context fields as
  `api.list_my_schools()`: `school_uuid`, `membership_uuid`, `school_year_uuid`, and
  `academic_term_uuid` are UUIDs; no internal BIGINT identifiers are returned.
- `POST /api/v1/schools/onboard` transactionally creates a school, administrator membership, first
  active school year, first active term, and default trial subscription when configured. It returns
  the new UUID-only school context and never exposes internal BIGINT identifiers.
- `GET /api/v1/schools/{school_uuid}/dashboard` requires the same ClassPilot JWT and returns the
  UUID-only dashboard summary from `api.get_dashboard_summary(…)`. All remaining values are
  aggregate counts; internal BIGINT identifiers are not returned.
- `GET /api/v1/schools/{school_uuid}/departments`, `/subjects`, `/sections`, `/rooms`, and
  `/teachers` expose bounded, tenant-authorized catalog pages. Query fields use `search`, `page`,
  `page_size`, and `school_year_uuid` for sections. Responses use `data.items` and `data.total`,
  and contain only public UUIDs and resource fields.
- `POST`/`PUT`/`DELETE` on the department, subject, section, and room collection routes expose
  validated, tenant-authorized, audited resource mutations.
- `POST`/`PUT`/`DELETE /api/v1/schools/{school_uuid}/teachers` expose validated, tenant-authorized,
  audited teacher mutations. School administrators can upload or remove photos through the
  tenant-scoped media routes below; photo metadata and media responses use public UUIDs only.
- `GET /api/v1/schools/{school_uuid}/school-years` and
  `GET /api/v1/schools/{school_uuid}/academic-terms?school_year_uuid=…` expose tenant-authorized,
  UUID-only academic-period reads. The corresponding `POST`/`PUT`/`DELETE` routes provide
  validated school-year and term mutations, while
  `POST /api/v1/schools/{school_uuid}/school-years/{school_year_uuid}/deped-calendar` invokes
  the authorized transactional reviewed-calendar setup.
- `GET /api/v1/schools/{school_uuid}/academic-terms/{academic_term_uuid}/scheduling-readiness`
  returns the authorized readiness diagnostics for the term. Diagnostic `entity_uuid` values are
  public UUIDs, and the endpoint never returns internal BIGINT identifiers.
- `GET`/`POST`/`PUT`/`DELETE` scheduling-input routes expose schedule shifts, time slots, teacher
  availability, and teaching assignments through tenant-authorized UUID contracts. Workload policy
  reads and teacher load-limit updates use `/teacher-load-policy` and `/teachers/{teacher_uuid}/load-limits`;
  policy references and all related records remain public UUIDs or explicit scalar fields.
- `GET /api/v1/schools/{school_uuid}/academic-terms/{academic_term_uuid}/scheduling-policies` and
  `POST`/`PUT`/`DELETE /api/v1/schools/{school_uuid}/scheduling-policies` expose reusable,
  tenant-authorized scheduling-policy profiles. `PUT` on the academic-term policy route selects the
  active profile for that term. Responses contain only public policy UUIDs and explicit weights.
- `GET`/`POST /api/v1/schools/{school_uuid}/academic-terms/{academic_term_uuid}/generation-jobs`,
  `DELETE /api/v1/schools/{school_uuid}/generation-jobs/{job_uuid}`, and the preview/finalize routes
  expose tenant-authorized advanced-generation job control through UUID-only DTOs. These endpoints
  queue and review staged worker results; they do not make worker hosting operational.
  Job lists include `expected_meeting_count` for the complete timetable, including any fixed
  placements in a scoped run, and timestamps for request, first start, and completion.
- The generation-job endpoint accepts `use_advanced_solver: false` for a standard run from
  scratch, with a time limit of at most 30 seconds. Advanced requests default to
  `use_advanced_solver: true` and require a writable subscription with `advanced_solver`. The
  same idempotency key can retry the same request, including its baseline and scope.
- The authenticated `GET .../scheduling-problem` and `POST .../browser-draft` routes support
  existing full-generation API clients. Submit the snapshot's `input_revision` when saving a
  complete result. The school UI uses generation jobs.
- Schedule-version reads expose `inputs_stale` for drafts that need regeneration. Editing,
  submitting for review, and generation require an administrator or scheduler role. Approval,
  change requests, and publication require an administrator or principal role. Service checks
  enforce tenant membership, role, and revisions and return UUID-only DTOs.
- `GET /api/v1/subscriptions/plans`, `GET /api/v1/schools/{school_uuid}/subscription`, and
  `GET`/`POST`/`DELETE /api/v1/schools/{school_uuid}/billing-requests` expose UUID-only plan,
  entitlement, usage, and manual billing-request contracts. These routes record billing intent only;
  they do not claim external payment success or activate a subscription.
- `/api/v1/platform/*` exposes platform-administrator context, overview, school status, subscription
  plan, billing review, audit-log, and curriculum-review contracts. Mutating routes are validated
  server-side and ordinary school administrators receive `403` from protected platform operations.
  Billing approval records a manual subscription decision and does not represent external payment
  provider confirmation.
- `GET /api/v1/schools/{school_uuid}/members` and
  `PUT /api/v1/schools/{school_uuid}/members/{membership_uuid}`, plus
  `GET`/`POST`/`DELETE /api/v1/schools/{school_uuid}/invitations` expose UUID-only member lifecycle
  and invitation contracts. Invitation creation returns a one-time claim code to the authenticated
  school administrator; the frontend still hands that code to the existing server-side invitation
  delivery remains an explicit server-side integration and is not treated as guaranteed by the API.
- `GET`/`PUT`/`DELETE /api/v1/schools/{school_uuid}/grade-levels` expose UUID-only grade-level
  configuration. Grade numbers are stable. Archiving a grade retains existing references and blocks
  new assignments. Adding an archived grade number restores its existing catalog record.
  Section writes require `grade_level_uuid`. Section reads also return the catalog's numeric
  `grade_level`, and section CSV imports resolve their numeric `grade_level` through the active
  school catalog. `GET`/`PUT`/`DELETE /api/v1/schools/{school_uuid}/curricula` expose versioned
  curriculum configuration, while `/curriculum-requirements` provides requirement reads and
  mutations with explicit subject and grade-level UUIDs. Learning groups use
  `/school-years/{school_year_uuid}/learning-groups`; all configuration writes are validated,
  tenant-authorized, and audited by the ASP.NET services.
- `GET /api/v1/schools/{school_uuid}/notifications` and `POST
/api/v1/schools/{school_uuid}/notifications/read` expose the authenticated recipient's
  notification center and read-state mutation. `GET`/`PUT
/api/v1/schools/{school_uuid}/notification-preferences` expose per-user delivery preferences;
  notification payloads contain public schedule-version UUIDs only.
- `GET`/`PUT /api/v1/schools/{school_uuid}/profile` expose the tenant-authorized school profile
  read and update contract. The read-only `supported_grade_levels` profile field reflects the
  active school grade catalog. The profile response exposes `logo_asset_uuid` when present.
  School administrators upload and remove
  logos through `POST`/`DELETE /api/v1/schools/{school_uuid}/media/profile/logo`.
- `GET /api/v1/schools/{school_uuid}/media/{asset_uuid}` returns an authorized image stream.
  `POST`/`DELETE /api/v1/schools/{school_uuid}/media/teachers/{teacher_uuid}/photo` manages
  tenant-authorized teacher photos. Uploads are limited to PNG, JPEG, and WebP files up to 2 MiB;
  files are kept outside the web root under the configured storage root and indexed by tenant and
  public asset UUID. The local filesystem adapter is replaceable with object storage without
  changing feature contracts; production deployments must add malware scanning, immutable backup,
  and object-storage lifecycle policies before accepting untrusted public uploads.
- `/api/v1/schools/{school_uuid}/teacher-portal/*` exposes administrator-managed teacher account
  links plus authenticated teacher context, published schedule, availability, absence, and
  effective daily-schedule reads and mutations. Every response uses public UUIDs; the linked Auth
  user UUID is never returned. The frontend cutover is disabled by default with
  `VITE_BACKEND_TEACHER_PORTAL_ENABLED`.
- `/api/v1/schools/{school_uuid}/substitutions/*` exposes absence review, published-entry lookup,
  substitute recommendations, schedule-exception creation, exception listing, and review. The
  published timetable remains immutable; approved operational changes are stored as exceptions.
  The frontend cutover is disabled by default with `VITE_BACKEND_SUBSTITUTIONS_ENABLED`.
- `GET`/`POST /api/v1/schools/{school_uuid}/imports` expose tenant-authorized import history and
  atomic CSV-row application; `GET /api/v1/schools/{school_uuid}/imports/{job_uuid}/errors` returns
  sanitized row errors. Import payloads and results use public UUIDs only, with
  `VITE_BACKEND_IMPORTS_ENABLED` disabled by default.
- ASP.NET validation and application errors use the shared envelope `{ "success": false,
"message": "…", "errors": … }`. Structured errors include a stable `code` and `trace_id`;
  validation errors use a field-to-message-array map. The frontend validates both the envelope
  and the feature DTO schema before accepting a response.
- The API starts a database transaction for each authenticated database call and sets the JWT
  context with transaction-local `set_config`. Pooled connections therefore cannot retain a prior
  user's identity after commit or rollback.
- HTTP error bodies use stable codes and a trace ID. PostgreSQL messages, SQL text, internal IDs,
  and schema details are not returned to the browser or written to structured API logs.

## Errors

API endpoints use stable, non-sensitive messages for authentication, authorization, invalid tenant relationships, and missing public resources. Responses never include SQL text, internal IDs, or unfiltered database errors.

## Abuse controls

ASP.NET Core applies an in-process fixed-window limiter to application endpoints. Feature endpoints
allow 120 requests per minute per authenticated user (or per client IP before authentication), while
login and registration allow 5 attempts per minute per client IP, while refresh and logout allow 30
requests per minute per client IP or authenticated user. Health endpoints are excluded. Rejections
return the standard API envelope, HTTP 429, and a `Retry-After` header. The deployment must configure trusted reverse-proxy networks
through `ForwardedHeaders:KnownNetworks` so anonymous limits use the real client IP; the supplied
Docker and Nginx deployment templates do this for their proxy networks.

Migration `202612010025` preserves existing public signatures while applying per-user/per-school
budgets to both tenant-creation contracts, invitation creation, imports, schedule persistence, teacher absence
submission, billing intent, and advanced generation enqueueing. A rejected budget returns stable HTTP
429 semantics. Import JSON is limited to 5 MiB; generated entry JSON is limited to 20 MiB and its
metadata to 64 KiB. Database throttles protect committed resources and workflows; CDN/API-gateway
limits remain required for malformed, unauthenticated, and rolled-back request floods.
