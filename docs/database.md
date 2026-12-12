# Database design

## Authority

The local PostgreSQL database is managed exclusively by the EF Core migration chain in
`backend/Data/Migrations`. The EF model and migration history are authoritative for development,
test, staging, and production databases.

Create and apply migrations with:

```bash
dotnet ef migrations add <MigrationName> --project backend --startup-project backend
dotnet ef database update --project backend --startup-project backend
```

The repository does not require a hosted database provider or provider-specific deployment CLI.

## Identifier convention

Every addressable application entity uses an internal `BIGINT` identity primary key and an immutable,
unique public `UUID`. Internal relationships use BIGINT foreign keys. Browser routes, requests,
responses, cache keys, worker messages, exports, and diagnostics use public UUIDs only.

## Schema

Application tables are stored in the `app` schema. The ASP.NET API exposes explicit DTOs and never
exposes raw entity rows or internal identity columns. Authentication identities and refresh sessions
are local application records in the same database.

## Scheduling integrity

Schedule resource bookings model teacher, section, learning-group, and room occupation. PostgreSQL
constraints and transactional EF Core services enforce half-open interval collision rules. PostgreSQL keeps bookings synchronized with edited entries and protects published and archived entries.
The API checks term input revisions and records edits and workflow transitions in the audit history.

## Test database

Backend integration tests use a disposable PostgreSQL database populated by
`backend.Tests/Integration/tenant_boundary_fixture.sql`. The fixture contains synthetic identities
and two isolated school tenants; it must never be applied to a developer or production database.

The CI workflow provisions PostgreSQL directly, applies the EF migrations, loads the fixture, and
runs the backend test suite against that database.
