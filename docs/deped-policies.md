# DepEd policy register

Reviewed on 2026-12-03. This register records source discovery and the narrow quantitative rules
implemented by ClassPilot. It does not claim DepEd certification or make the bundled synthetic
curriculum values official.

## Verified issuance identity

- [DO 005, s. 2024](https://www.deped.gov.ph/wp-content/uploads/DO_s2024_005.pdf) —
  _Rationalization of Teachers’ Workload in Public Schools and Payment of Teaching Overload_,
  issued 2024-04-29. It establishes an eight-hour workday, ordinarily comprising 360 minutes of
  actual classroom teaching and 120 minutes of ancillary tasks; 1,800 classroom-teaching minutes
  and 600 ancillary minutes make up the stated week. Class advising counts as 60 teaching-load
  minutes per day.
- [DM 053, s. 2024](https://www.deped.gov.ph/wp-content/uploads/DM_s2024_053.pdf) —
  implementation guidance for DO 005. It states that teachers must not be required to exceed 360
  classroom-teaching minutes per day and that exigency overload above that point must be compensated
  and cannot exceed an additional 120 minutes per day.
- [DO 010, s. 2024](https://www.deped.gov.ph/2024/07/23/july-23-2024-do-010-s-2024-policy-guidelines-on-the-implementation-of-the-matatag-curriculum/) — _Policy Guidelines on the Implementation of the MATATAG Curriculum_, issued 2024-07-23.
- [DO 012, s. 2024](https://www.deped.gov.ph/2024/09/18/september-18-2024-do-012-s-2024-amendment-to-deped-order-no-010-s-2024-policy-guidelines-on-the-implementation-of-the-matatag-curriculum/) — amendment to DO 010, issued 2024-09-18.
- [DO 017, s. 2026](https://www.deped.gov.ph/2026/06/?cat=8) — _Strengthened Senior High School Curriculum_, listed by DepEd on 2026-06-04.
- [Strengthened SHS program portal](https://www.deped.gov.ph/strengthened-shs-program/) — current curriculum guides and issuances. As of the review date, DepEd states all Grade 11 learners enter the strengthened curriculum in SY 2026–2027, while Grade 12 learners outside pilot schools continue the existing SHS curriculum; schools may offer only tracks/electives for which teachers and learning resources exist.
- [DO 009, s. 2026](https://ozamiz.deped.gov.ph/wp-content/uploads/2026/04/DM-208-S.-2026.pdf#page=3) — _Guidelines on the Implementation of the Three-Term School Calendar in Basic Education_, issued 2026-04-16. It establishes the three-term calendar for public basic education and fixes SY 2026–2027 from 2026-06-08 through 2027-04-08 with 201 class days. DepEd will issue the detailed activity schedule for each succeeding year separately.

## Implementation rule

No instructional minutes, subject frequency, overload threshold, transition rule, or curriculum template is considered verified merely because an issuance exists. Before activation, a policy administrator must record the exact provision, affected grade/year/term, effective dates, source URL, reviewer, verification date, and approval. Superseded versions remain immutable for historical schedules.

All current seed/fixture curricula and load values are synthetic and must be displayed as unverified samples.

## Implemented workload envelope

Migration `202612020029` records the reviewed DO 005/DM 053 source as an immutable policy version.
For public secondary, public integrated, and science high schools, ordinary teacher limits remain at
360 minutes per day and 1,800 minutes per week. A higher configured limit requires an auditable
approved-overload reference and cannot exceed 480 minutes per day. ClassPilot uses 2,400 minutes as
the conservative five-workday overload ceiling derived from the daily 480-minute ceiling; this
weekly overload ceiling is an application guardrail, not a separately quoted policy value.

The database enforces this boundary below the browser and audits whether overload was authorized
without copying the authorization text into the audit event. Private, laboratory, and other school
types retain school-defined limits and are not represented as covered by the DepEd public-school
policy. Class advising, remediation, and enhancement time only contributes to solver load when the
school represents it as a scheduled teaching assignment; ClassPilot does not infer duties that are
absent from school data.

Curriculum versions require exact provision-level review before a trusted platform reviewer may
represent them as verified. Migration `202612020030` provides that review boundary: approval requires
an official DepEd URL, at least one active instructional requirement, and auditable notes; any later
school edit clears stale approval provenance. No bundled curriculum template is currently marked
verified.

## Implemented school-calendar and curriculum gate

Migration `202612030038` records the reviewed DO 009 SY 2026–2027 envelope as an immutable policy
version. For public secondary, public integrated, and science high schools, scheduling readiness now
requires the exact reviewed school-year outer dates, exactly three ordered non-overlapping terms,
Term 1 beginning with the school year, and Term 3 ending with it. Onboarding creates all three terms;
the first-term boundary remains editable because DO 009 does not make the application's suggested
intermediate boundary an official national date.

Migration `202612030039` adds an explicit, audited repair action for an authorized school manager.
For SY 2026–2027 it applies the reviewed outer dates and the school-confirmed intermediate dates
2026-09-25 and 2027-01-08, producing Term 1 (2026-06-08–2026-09-25), Term 2
(2026-09-26–2027-01-08), and Term 3 (2027-01-09–2027-04-08). Those two intermediate dates are
configuration decisions confirmed for this deployment; the UI and documentation must not describe
them as dates issued by DepEd. The repair preserves public UUIDs and is blocked when a non-draft
schedule exists, so reviewed or historical scheduling records are never silently reinterpreted.

The same readiness boundary requires an active curriculum version that a trusted platform reviewer
approved from an official DepEd source. Every active teaching assignment must match a requirement
for its subject and each affected grade, including weekly frequency, meeting duration, weekly
instructional minutes, consecutive periods, and required room type. The persistence API already
refuses schedule generation while any readiness error remains, so these checks are re-evaluated at
the authorized database boundary rather than trusted to the browser.

The policy row records the required 201 class days, but ClassPilot does not yet model a dated
instructional-day and suspension calendar. It therefore does **not** claim to verify the 201-day
count, holidays, local suspensions, or every detailed activity in the annual memorandum. Those
items require a reviewed dated calendar before full calendar compliance can be represented.
