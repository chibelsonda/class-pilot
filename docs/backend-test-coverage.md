# Backend test coverage

The backend test project is `backend.Tests/ClassPilot.Api.Tests.csproj` and uses xUnit.

## Coverage layers

- `PublicApiResponseContractTests` verifies response DTOs do not expose internal `id` or
  `*_id` properties.
- `ApiBoundaryTests` verifies public health behavior and unauthenticated API access.
- `AuthApiBoundaryTests` verifies validation and authentication behavior for register, login,
  refresh, and logout.
- `AuthApiFlowTests` verifies register, login, refresh-token rotation, logout, and refresh-token
  revocation against PostgreSQL.
- `AuthorizedEndpointBoundaryTests` discovers every protected `/api/v1` route from ASP.NET Core's
  endpoint table and verifies that it rejects unauthenticated requests.
- Tenant-boundary integration tests verify authenticated success and cross-school authorization
  for the migrated feature groups.
- `SchedulingJobsApiFlowTests` verifies enqueue, listing, idempotent retry, cancellation, and the
  enabled ASP.NET/OR-Tools worker path from queue lease through staged preview.
- `ScheduleWorkflowApiFlowTests` verifies finalization, UUID-only entry/edit responses, move,
  undo/redo, review transitions, publication, and review history.
- `TeacherPortalApiFlowTests` verifies linked-teacher context, account-link reads, availability
  CRUD, and absence submission/cancellation.
- `PlatformApiFlowTests` verifies platform-administrator context, overview, school, plan, billing,
  audit, and curriculum-review reads.
- `ImportsApiFlowTests` verifies failed import persistence, row-error retrieval, job listing, and
  cross-tenant isolation.
- `SubstitutionsApiFlowTests` verifies approved absence review, published-entry lookup, substitute
  recommendations, exception creation, exception review, and UUID-only exception responses.
- `DatabaseSessionIsolationTests` verifies that transaction-local authentication context does not
  leak between pooled PostgreSQL sessions.

## Running the suite

```bash
dotnet test backend.Tests/ClassPilot.Api.Tests.csproj
```

To enable the complete disposable PostgreSQL suite locally:

```bash
psql -d postgres -c "create database classpilot_test"
env ASPNETCORE_ENVIRONMENT=Development \
  CLASSPILOT_DATABASE_URL='Host=/var/run/postgresql;Database=classpilot_test;Username=chicote' \
  dotnet run --project backend/ClassPilot.Api.csproj -- migrate-database
psql -d classpilot_test -f backend.Tests/Integration/tenant_boundary_fixture.sql
env CLASSPILOT_TEST_CONNECTION_STRING='Host=/var/run/postgresql;Database=classpilot_test;Username=chicote' \
  CLASSPILOT_TEST_TENANT_A_USER_ID='90000000-0000-4000-8000-000000000001' \
  CLASSPILOT_TEST_TENANT_A_SCHOOL_UUID='10000000-0000-4000-8000-000000000001' \
  CLASSPILOT_TEST_TENANT_B_USER_ID='90000000-0000-4000-8000-000000000002' \
  CLASSPILOT_TEST_TENANT_B_SCHOOL_UUID='10000000-0000-4000-8000-000000000010' \
  dotnet test backend.Tests/ClassPilot.Api.Tests.csproj
```

The route and auth boundary tests run without a database fixture. The data-dependent tenant tests
require `CLASSPILOT_TEST_CONNECTION_STRING` and the two-school variables documented by
`TenantFixture`. They must run against a disposable PostgreSQL database populated by
`backend.Tests/Integration/tenant_boundary_fixture.sql`, not the developer database.

The suite intentionally separates authorization coverage from feature-success coverage: every
protected route is checked for authentication, while destructive and tenant-specific success tests
remain isolated behind the disposable fixture.
