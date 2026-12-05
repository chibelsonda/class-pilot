# Scheduling engine

## Implemented browser solver (fixture/local only)

The TypeScript engine has no Vue, DOM, Pinia, or hosted-provider dependency. It accepts a versioned UUID-only problem, validates it with Zod, expands assignments into meetings, generates room/time candidates, registers locked entries, and searches with backtracking.

The browser worker is currently available for the synthetic fixture only. The local ASP.NET API does
not yet expose the problem-snapshot and browser-result persistence
contract, so `VITE_BROWSER_SOLVER_AVAILABLE=false` keeps persisted browser draft generation disabled.
The advanced generation-job endpoints remain a separate deployment-gated workflow and require a
configured solver worker before they can be treated as operational.

Current heuristics include minimum remaining values, deterministic seeded candidate ordering, forward candidate filtering, resource occupancy checks, daily/weekly teaching-load pruning, and active-policy preference scoring. The solver retains its best feasible partial result and reports cancellation and timeout separately from infeasibility.

Time ranges are integer minutes and half-open. Thus `[450, 510)` and `[510, 570)` are adjacent but do not overlap.
All newly created shifts, time slots, availability windows, and assignment durations use quarter-hour
boundaries: starts and ends must be `HH:00`, `HH:15`, `HH:30`, or `HH:45`. The timeline editor snaps
to the same 15-minute interval, while existing API records remain readable so they can be corrected
through the scheduling-input forms.

## Current hard constraints

- Teacher, section, and room collision prevention.
- Cross-section learning-group collision prevention through member-section resource sets.
- Teacher availability and active instructional-slot coverage for rooms.
- Teacher qualification preflight.
- Room type and capacity.
- Exact meeting duration across the required number of adjacent instructional periods within one day and shift.
- Daily and weekly teacher limits.
- Configurable maximum consecutive teaching periods.
- Locked-entry preservation and validation.
- Required meeting count through independent result validation.

The local database and UI model learning groups, breaks, shifts, consecutive-period requirements, term boundaries, reserved slots, teacher availability, teaching loads, and pre-generation readiness diagnostics. Migration `202612010008` converts active-term records into an authorized UUID-only snapshot. Each assignment carries its allowed shift slots and every affected member section, so the solver rejects cross-group collisions and wrong-shift candidates. Candidate construction represents a multi-period meeting with its complete ordered slot UUID block while retaining the first slot as its stable anchor. Adjacent room-slot windows are treated as continuous coverage for a multi-period block. Readiness, browser validation, transactional persistence, and timetable edit options all require the same block length, adjacency, shift, and total duration.

For covered public schools, migration `202612030038` also blocks generation unless the active school
year follows a reviewed DepEd annual calendar policy and each active assignment matches an active,
platform-approved curriculum requirement for every affected grade. This is a pre-generation and
server-persistence gate; it does not turn synthetic subjects or unreviewed frequency values into
official curriculum data.

## Version-based regeneration

The engine can start from any schedule version in the active term. A full regeneration preserves explicitly locked entries. A teacher- or class-scoped regeneration fixes every baseline entry outside the selected resource and also preserves explicit locks inside the scope. Carried-forward entries retain their original persisted lock state, so using them as fixed solver inputs does not silently turn them into permanent locks in a new draft. The selected baseline, scope, and resource UUID are recorded in generation metadata when a generation workflow persists them. These options are currently exercised by the fixture and generation-job design, not by the disabled local browser-persistence path.

## Weighted preferences

The active academic term can select a reusable policy profile. Candidate ordering scores teacher and section gaps, repeated same-day subject meetings, teacher-preferred periods, back-to-back room transfers, designated rooms, excessive consecutive teaching, and early/late placements. Presets provide balanced, teacher-friendly, section-friendly, room-efficient, and minimal-change starting points; custom weights range from 0–100. A feasible result reports a weighted preference penalty when preferences remain unsatisfied. Hard constraints are checked before scoring and cannot be traded for a lower penalty.

Only a complete feasible result that passes the independent client validator is eligible for persistence. The validator reconstructs the candidate set rather than trusting derived result fields; it rejects unknown, duplicate, missing, or tampered meetings and verifies locked placement and persisted lock state. Any future ASP.NET persistence endpoint must treat browser or worker results as untrusted, resolve all UUIDs inside the tenant, repeat the hard-constraint checks, and insert occupation ranges transactionally. PostgreSQL exclusion constraints remain the final collision backstop. Migration `202612020031` adds deferred database checks for the active maximum-consecutive-period policy and preservation of every locked entry when generation declares a baseline schedule.

## Concurrent administrators

The local UI does not open a realtime schedule-change stream. Schedule edits still carry the schedule revision observed by the caller; the local backend rejects a stale revision, so correctness does not depend on client-side refresh timing.

Any enabled generation workflow must run against an immutable client or job snapshot rather than continuously re-solving while inputs change. Finalization must re-resolve current tenant records and hard constraints in one transaction. Scheduling-input writes and schedule saves share a term advisory lock, and migration `202612020031` stamps every new draft with the server-owned input revision it validated. Assignment, availability, shift, room, qualification, policy, and related resource changes advance that revision; a stale draft cannot enter review, approval, or publication. Advanced jobs are designed to finalize through the same validator. Separate draft schedule versions intentionally remain independent workspaces; collision exclusion is enforced within each version.

When a generation workflow is enabled, its immutable snapshot must be invalidated before persistence
if the server-owned input revision
changes. Database revision and advisory-lock checks remain authoritative regardless of client
refresh or notification delivery.

Users can disable the optional live-collaboration subscriptions from Settings. This preference is
stored in the current browser and controls both scheduling-input and timetable-version streams. It
does not disable transactional conflict validation, optimistic revision checks, advisory locks, or
manual page refreshes.

## Worker protocol

The UI creates a dedicated module worker for each run. It receives `{ type: 'solve', request_id, problem }` and emits progress and a final result. Cancellation terminates the worker, which guarantees prompt stop even while synchronous search is executing.

## Advanced CP-SAT worker

The ASP.NET hosted worker implements the migration `202612010022` lease protocol with the .NET
OR-Tools package. It verifies the UUID-only snapshot against the lease tenant/term, renews the lease
with a heartbeat, and stops CP-SAT on cancellation or heartbeat failure. `INFEASIBLE` and `UNKNOWN`
are mapped separately; `UNKNOWN` is a timeout, never proof of infeasibility.

The CP-SAT model enforces the same hard constraints listed above. Its integer-scaled objective covers
actual-minute teacher and section gaps, same-day repetition, preferred teacher periods, adjacent
teacher room transfers, designated rooms, longest consecutive load beyond two periods, early/late
placement, and movement from every feasible baseline placement. Migration `202612010024` enriches
new immutable jobs with only the assignment, slot, and room UUIDs plus meeting indexes needed for
movable-baseline scoring. A separate validator reconstructs the chosen candidates and rechecks
completeness, persisted lock state, collisions, loads, and consecutive periods before the worker
submits a result. PostgreSQL still performs the authoritative tenant-aware transactional validation
during user-authorized finalization.

## Solver limitations and benchmarks

The browser solver is a correct foundation solver, not a claim of optimality. It currently stops at
the first complete feasible solution; weighted preferences guide candidate ordering but are not a
proof of a globally optimal score. Arbitrary three-or-more-entry batch moves, randomized restarts,
branch-and-bound, and local improvement remain pending. Partial regeneration currently supports one
teacher or one class/learning group per run rather than an arbitrary set.

Room-specific blackout and equipment-reservation calendars are not yet separate scheduling inputs;
rooms currently inherit the term's active instructional slots.

The CP-SAT worker and its deployment-gated generation-job UI are implemented and locally validated.
Representative school-data load tests, operational dashboards, and staging failure drills remain
pending; a feasible time-limited result is not an optimality proof.
