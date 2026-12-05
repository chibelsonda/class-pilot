# Engineering instructions

## Definition of done

A change is complete only when its TypeScript types, lint, focused tests, production build, authorization boundary, UUID exposure, documentation, and accessible interaction states have been checked in proportion to risk. Never describe an unfinished workflow as operational.

## Architecture

- Keep UI business code in `ui/src/features/<domain>` and pure scheduling logic in `ui/src/engine`.
- The engine must not depend on Vue, Pinia, the DOM, or persistence providers.
- Put code in `shared` only after it has more than one genuine consumer.
- Prefer small functions, explicit DTOs, composition, and pure calculations.
- Use strict TypeScript. Do not use `any`, unsafe casts, silent error handling, or hardcoded production data.

## Identifiers and APIs

- Application tables use `BIGINT GENERATED ALWAYS AS IDENTITY` primary keys.
- Publicly addressable records also use an immutable, unique, generated `uuid`.
- Internal relationships use BIGINT foreign keys; application identities remain UUIDs.
- Browser routes, forms, cache keys, worker messages, requests, responses, exports, and diagnostics use public UUIDs only.
- Never expose an internal `id` or `*_id` from API responses, errors, messages, or frontend types.
- Resolve UUIDs inside authorized application services and always verify tenant ownership. A UUID is not authorization.

## Database security

- Store application tables in `app` and expose only explicit DTO contracts through the ASP.NET API.
- Enforce tenant and sensitive-data authorization in the API and database constraints.
- Keep persistence operations explicit, schema-qualified through EF Core mappings, and limited to the required service boundary.
- Protect public UUIDs from updates and use composite tenant foreign keys where cross-tenant references are possible.
- Published schedules are immutable. Persist scheduling changes and resource bookings transactionally.

## UI and accessibility

- Use Vue 3 Composition API and `<script setup lang="ts">`.
- Use Tailwind and Headless UI; do not add component frameworks.
- Forms use VeeValidate and Zod, retain recoverable input, prevent duplicate submission, and expose accessible field errors.
- Maintain keyboard operation, visible focus, WCAG 2.2 AA contrast, reduced-motion support, and non-color status cues.
- Do not add fake metrics, nonfunctional controls, or simulated backend success.

## Scheduling

- Time intervals are half-open: `[start, end)`.
- Fundamental teacher, section/group, and room collisions are always hard constraints.
- A timeout is not infeasibility, and a partial result is not complete.
- Validate solver output independently before persistence or publication.
- Use public UUIDs at worker boundaries; temporary indexes inside solvers are not database identifiers.

## Testing

- Add unit coverage for pure logic and schemas, component coverage for interaction states, database tests for authorization/API exposure, and end-to-end coverage for critical workflows.
- Never weaken a test just to make it pass.
- Use synthetic identities and data only.
