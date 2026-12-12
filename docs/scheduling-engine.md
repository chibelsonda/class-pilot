# Schedule generation and publication

## School workflow

1. Open **Generate a master schedule** in the active term. Readiness checks for eligible
   placements using the same section shifts, period blocks, availability, and room constraints as
   generation. Readiness identifies missing or incompatible inputs. A successful check does not
   guarantee a complete timetable.
2. Select **Generate draft** for a standard run from scratch. Administrators and schedulers can
   queue and cancel jobs. The button starts a standard run with a 30-second solver budget.
   The generation panel shows the live wait or elapsed time, required meetings in the
   timetable, solver time limit, and scope. The timer measures time since the request or first start.
   The panel keeps the latest outcome visible after the run ends.
3. When the job shows **Draft ready**, select **Open draft**. The server independently validates
   the result, saves a draft, and opens that version in the master timetable. A cancelled, timed
   out, infeasible, or incomplete result stays outside the timetable.
4. Edit the draft and submit it for review. Administrators and schedulers can submit.
   Administrators and principals can request changes, approve, and publish. Publication archives
   the previously published version in the term.

An authorized, writable subscription with `advanced_solver` enables weighted optimization and
longer runs. Advanced options can start from a baseline and regenerate the whole timetable or
scope the run to one teacher, section, or learning group. Every baseline placement outside the
scope is fixed. A section scope also includes lessons for learning groups that contain that
section. Explicit locks stay fixed and retain their persisted lock state. During scoped runs,
assignments marked for preservation also retain their baseline placements. If a required fixed
placement is missing or no longer valid, select a current baseline or run full generation first.

## Constraints and persistence

- Intervals are half-open. A lesson ending at 09:00 and another starting at 09:00 can share a resource.
- Teacher, room, section, and overlapping learning-group occupancy are hard constraints.
- Lessons use contiguous instructional periods in the class’s shift. A learning group needs a
  common shift for all its member sections. Room capacity, room type, teacher qualification,
  availability, workload, and consecutive teaching limits apply.
- Available and preferred windows supply teacher availability. Unavailable windows take
  precedence wherever they overlap.
- The worker solves a UUID-only snapshot. The server validates selected placements against the
  captured inputs and checks the term’s current input revision before saving. It checks freshness
  again before draft edits, review submission, approval, and publication. Drafts with changed
  inputs or missing revision history remain readable. An editor can validate a draft with missing
  history from Master Timetable. Validation checks every saved meeting against the current inputs
  and refreshes bookings in the same transaction. Drafts that pass keep their existing placements
  and become editable. The timetable links to a newer current draft when one is available.
- PostgreSQL updates resource bookings from entry changes in the same transaction. The exclusion
  constraint checks the final state of a move or swap. Changing a schedule requires its current
  edit revision, and PostgreSQL protects published and archived entries from writes.

## Engines and deployment

The ASP.NET hosted worker uses OR-Tools CP-SAT and PostgreSQL leases, heartbeats, and bounded
retries. A timeout means the search did not finish within its budget. An advanced run can return
a complete feasible result at the time limit, which may still leave room for optimization.
Representative school-size load tests and operational drills are deployment gates. Follow the
[deployment guide](deployment.md#scheduling-worker) before enabling school generation.

The framework-independent TypeScript solver and Web Worker remain available through the synthetic
fixture in development and test builds. The authenticated snapshot and browser-draft endpoints
remain available for existing API clients. Browser draft submissions must include the
`input_revision` returned with the snapshot and pass the same server placement validator.
