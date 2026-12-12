# Architecture

## System boundary

The browser is a Vue SPA deployed as static assets. It authenticates with the ASP.NET Core API and
calls UUID-only HTTP contracts under `/api/v1`. The API resolves internal BIGINT relationships,
enforces authentication and tenant ownership, and persists through EF Core against local PostgreSQL.

```text
Vue feature modules
  ├─ TanStack Vue Query → ASP.NET Core UUID-only HTTP API
  ├─ Pinia → local session/context/UI state
  └─ Synthetic fixture → Web Worker → pure TypeScript engine
                                      └─ independent validator

ASP.NET Core HTTP API → EF Core entities/configurations → PostgreSQL BIGINT tables

Notification transaction → PostgreSQL email outbox → server-side mail provider (planned)

Leased generation job → ASP.NET hosted CP-SAT worker → independent worker validator
                                            → staged UUID-only result
                                            → authorized PostgreSQL finalization
```

The generation queue stores a UUID-only snapshot and publishes job status to the scheduling page.
Opening a ready result finalizes the draft through the API and navigates to that version in the
timetable. The same queue serves standard and advanced generation.

The worker is hosted inside the ASP.NET process and is enabled with `Scheduling__Worker__Enabled=true`.
It renews leases, propagates cancellation into CP-SAT, rejects a lease/snapshot tenant mismatch,
independently validates complete results, and persists only public UUID fields in staged results.
Deployment still requires resource limits, monitoring, and staging failure drills before production.

Migrations `202612010026`–`202612010028` and `deliver-notification-emails` provide the external notification boundary.
The browser can only opt in or out; it cannot lease work, supply a recipient address, or call the
provider. A trusted server-side schedule invokes the function, which leases UUID-addressed outbox
records and records sanitized outcomes. Provider configuration and hosted scheduling remain
deployment responsibilities.

## Frontend boundaries

- `ui/src/app`: layouts, router, and providers.
- `ui/src/features`: pages, components, schemas, services, and feature-local state.
- `ui/src/shared`: reusable UI, validation, utilities, and public infrastructure.
- `ui/src/engine`: framework-independent normalization, constraints, validation, and solving.
- `ui/src/workers`: message adapters only.

Vue Query owns remote data. Pinia owns active tenant/term context and transient scheduling results. Switching tenant must cancel requests and clear tenant-sensitive cache entries before the new context renders.

The root app applies the saved theme to the document, including routes outside the authenticated layout. Master Timetable and Schedule Views use the same timeline grid and draw subject tints against the current theme's card background. Both edges of each schedule card use the time axis's scale, including bands expanded to make shorter meetings readable.

The migrated feature services use the typed ASP.NET HTTP client. No hosted-provider adapter is part
of the runtime.

## Application content layout

Authenticated pages use one hybrid, route-controlled content canvas in `AppLayout`. The sticky
header and main content always share the same centered width and responsive side gutters:

- `standard` is fluid up to `1600px` and is used for dashboards, configuration, catalog, settings,
  and subscription pages where scan length and readable grouping matter more than column count.
- `wide` is fluid up to `1920px` and is reserved for dense operational screens such as scheduling
  inputs, the master timetable, substitutions, teacher/member tables, imports, and the teacher
  portal.

Every route rendered as a child of `AppLayout` must declare `meta.contentWidth` explicitly as
`standard` or `wide`. Pages must not add another top-level `max-width`, horizontal page padding, or
independent centering container; local width limits are appropriate only for prose, forms, and
focused controls inside the shared canvas. Standalone authentication and onboarding flows may use
their own focused containers because they do not render inside the application shell; the separate
platform-administration shell mirrors the `wide` cap.

## Scheduling flow

The API builds a term snapshot and uses the solver's candidate rules for readiness and placement
validation. Generation and write workflows lock the term while checking its input revision. Draft
edits validate the complete proposed set of placements and PostgreSQL derives resource bookings
from the changed entries transactionally. The timetable keeps an optimistic edit revision for
concurrent editors.

## Trust boundaries

Browser validation improves usability but is not authoritative. Final schedule validation, writes, approval, publication, imports, and entitlements must be enforced transactionally in PostgreSQL or narrowly scoped server orchestration. The local API does not provide hosted Realtime; clients use explicit refresh/error states, while optimistic revisions and transactional row locks remain authoritative.
