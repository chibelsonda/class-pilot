-- Synthetic-only fixture for the EF Core backend tenant-boundary tests.
-- Apply after `dotnet ef database update` in a disposable PostgreSQL database.
-- Never apply this fixture to the developer or production database.

\set ON_ERROR_STOP on

begin;

insert into app.users (uuid, email, display_name, password_hash, role, is_active, email_confirmed_at)
values
    ('90000000-0000-4000-8000-000000000001', 'classpilot-tenant-a@example.test', 'ClassPilot Tenant A', 'test-only-password-hash', 'user', true, now()),
    ('90000000-0000-4000-8000-000000000002', 'classpilot-tenant-b@example.test', 'ClassPilot Tenant B', 'test-only-password-hash', 'user', true, now()),
    ('90000000-0000-4000-8000-000000000003', 'classpilot-platform-admin@example.test', 'ClassPilot Platform Administrator', 'test-only-password-hash', 'user', true, now()),
    ('90000000-0000-4000-8000-000000000004', 'classpilot-viewer@example.test', 'ClassPilot Viewer', 'test-only-password-hash', 'user', true, now()),
    ('90000000-0000-4000-8000-000000000005', 'classpilot-scheduler@example.test', 'ClassPilot Scheduler', 'test-only-password-hash', 'user', true, now()),
    ('90000000-0000-4000-8000-000000000006', 'classpilot-principal@example.test', 'ClassPilot Principal', 'test-only-password-hash', 'user', true, now())
on conflict (uuid) do update
set email = excluded.email,
    display_name = excluded.display_name,
    is_active = true;

insert into app.schools (
    uuid, name, school_code, school_type, region, schools_division, district,
    timezone, status
)
values
    ('10000000-0000-4000-8000-000000000001', 'ClassPilot Tenant A School', 'TEST-A', 'public_secondary', 'Test Region', 'Test Division', 'Test District', 'Asia/Manila', 'active'),
    ('10000000-0000-4000-8000-000000000010', 'ClassPilot Tenant B School', 'TEST-B', 'public_secondary', 'Test Region', 'Test Division', 'Test District', 'Asia/Manila', 'active')
on conflict (uuid) do update
set name = excluded.name,
    status = 'active';

insert into app.grade_levels (school_id, grade_number, label, stage)
select school.id, grade.number, 'Grade ' || grade.number,
    case when grade.number <= 10 then 'junior_high' else 'senior_high' end
from app.schools school
cross join generate_series(7, 12) as grade(number)
where school.uuid in ('10000000-0000-4000-8000-000000000001', '10000000-0000-4000-8000-000000000010')
on conflict (school_id, grade_number) do update
set is_active = true, archived_at = null;

insert into app.school_years (uuid, school_id, name, starts_on, ends_on, is_active)
select fixture.year_uuid, school.id, '2026-2027', date '2026-06-08', date '2027-04-08', true
from (values
    ('10000000-0000-4000-8000-000000000002'::uuid, '10000000-0000-4000-8000-000000000001'::uuid),
    ('10000000-0000-4000-8000-000000000011'::uuid, '10000000-0000-4000-8000-000000000010'::uuid)
) as fixture(year_uuid, school_uuid)
join app.schools school on school.uuid = fixture.school_uuid
on conflict (uuid) do update
set is_active = true,
    archived_at = null;

insert into app.academic_terms (uuid, school_id, school_year_id, name, sequence, starts_on, ends_on, is_active)
select fixture.term_uuid, school.id, school_year.id, 'Term 1', 1, date '2026-06-08', date '2027-04-08', true
from (values
    ('10000000-0000-4000-8000-000000000003'::uuid, '10000000-0000-4000-8000-000000000001'::uuid, '10000000-0000-4000-8000-000000000002'::uuid),
    ('10000000-0000-4000-8000-000000000012'::uuid, '10000000-0000-4000-8000-000000000010'::uuid, '10000000-0000-4000-8000-000000000011'::uuid)
) as fixture(term_uuid, school_uuid, year_uuid)
join app.schools school on school.uuid = fixture.school_uuid
join app.school_years school_year on school_year.uuid = fixture.year_uuid
on conflict (uuid) do update
set is_active = true,
    archived_at = null;

insert into app.departments (uuid, school_id, name, code, is_active)
select fixture.department_uuid, school.id, 'Science and Mathematics', 'SCI', true
from (values
    ('20000000-0000-4000-8000-000000000001'::uuid, '10000000-0000-4000-8000-000000000001'::uuid),
    ('20000000-0000-4000-8000-000000000010'::uuid, '10000000-0000-4000-8000-000000000010'::uuid)
) as fixture(department_uuid, school_uuid)
join app.schools school on school.uuid = fixture.school_uuid
on conflict (uuid) do update
set is_active = true;

insert into app.subjects (uuid, school_id, department_id, code, name, required_room_type, is_active)
select fixture.subject_uuid, school.id, department.id, 'MATH7', 'Mathematics 7', 'classroom', true
from (values
    ('20000000-0000-4000-8000-000000000002'::uuid, '10000000-0000-4000-8000-000000000001'::uuid, '20000000-0000-4000-8000-000000000001'::uuid),
    ('20000000-0000-4000-8000-000000000011'::uuid, '10000000-0000-4000-8000-000000000010'::uuid, '20000000-0000-4000-8000-000000000010'::uuid)
) as fixture(subject_uuid, school_uuid, department_uuid)
join app.schools school on school.uuid = fixture.school_uuid
join app.departments department on department.uuid = fixture.department_uuid
on conflict (uuid) do update
set is_active = true;

insert into app.rooms (uuid, school_id, code, name, room_type, capacity, is_active)
select fixture.room_uuid, school.id, 'ROOM-1', 'Test Classroom 1', 'classroom', 45, true
from (values
    ('50000000-0000-4000-8000-000000000001'::uuid, '10000000-0000-4000-8000-000000000001'::uuid),
    ('50000000-0000-4000-8000-000000000010'::uuid, '10000000-0000-4000-8000-000000000010'::uuid)
) as fixture(room_uuid, school_uuid)
join app.schools school on school.uuid = fixture.school_uuid
on conflict (uuid) do update
set is_active = true;

insert into app.rooms (uuid, school_id, code, name, room_type, capacity, is_active)
select '50000000-0000-4000-8000-000000000002'::uuid, school.id, 'ROOM-2', 'Test Classroom 2', 'classroom', 45, true
from app.schools school
where school.uuid = '10000000-0000-4000-8000-000000000001'::uuid
on conflict (uuid) do update
set is_active = true;

insert into app.rooms (uuid, school_id, code, name, room_type, capacity, is_active)
select '50000000-0000-4000-8000-000000000011'::uuid, school.id, 'ROOM-2', 'Test Classroom 2', 'classroom', 45, true
from app.schools school
where school.uuid = '10000000-0000-4000-8000-000000000010'::uuid
on conflict (uuid) do update
set is_active = true;

insert into app.sections (uuid, school_id, school_year_id, code, name, grade_level_id, student_count, is_active)
select fixture.section_uuid, school.id, school_year.id, '7-A', 'Grade 7 - A', grade.id, 30, true
from (values
    ('40000000-0000-4000-8000-000000000001'::uuid, '10000000-0000-4000-8000-000000000001'::uuid, '10000000-0000-4000-8000-000000000002'::uuid),
    ('40000000-0000-4000-8000-000000000010'::uuid, '10000000-0000-4000-8000-000000000010'::uuid, '10000000-0000-4000-8000-000000000011'::uuid)
) as fixture(section_uuid, school_uuid, year_uuid)
join app.schools school on school.uuid = fixture.school_uuid
join app.school_years school_year on school_year.uuid = fixture.year_uuid
join app.grade_levels grade on grade.school_id = school.id and grade.grade_number = 7
on conflict (uuid) do update
set is_active = true;

insert into app.teachers (uuid, school_id, department_id, employee_number, first_name, last_name, email, auth_user_id, is_active)
select fixture.teacher_uuid, school.id, department.id, 'T-0001', 'Test', 'Teacher', 'teacher-a@example.test', users.uuid, true
from (values
    ('30000000-0000-4000-8000-000000000001'::uuid, '10000000-0000-4000-8000-000000000001'::uuid, '20000000-0000-4000-8000-000000000001'::uuid, '90000000-0000-4000-8000-000000000001'::uuid),
    ('30000000-0000-4000-8000-000000000010'::uuid, '10000000-0000-4000-8000-000000000010'::uuid, '20000000-0000-4000-8000-000000000010'::uuid, '90000000-0000-4000-8000-000000000002'::uuid)
) as fixture(teacher_uuid, school_uuid, department_uuid, user_uuid)
join app.schools school on school.uuid = fixture.school_uuid
join app.departments department on department.uuid = fixture.department_uuid
join app.users users on users.uuid = fixture.user_uuid
on conflict (uuid) do update
set is_active = true,
    archived_at = null,
    auth_user_id = excluded.auth_user_id;

insert into app.teachers (uuid, school_id, department_id, employee_number, first_name, last_name, email, is_active)
select '30000000-0000-4000-8000-000000000011'::uuid,
    school.id,
    department.id,
    'T-0002',
    'Substitute',
    'Teacher',
    'substitute-b@example.test',
    true
from app.schools school
join app.departments department on department.school_id = school.id
where school.uuid = '10000000-0000-4000-8000-000000000010'::uuid
  and department.uuid = '20000000-0000-4000-8000-000000000010'::uuid
on conflict (uuid) do update
set is_active = true,
    archived_at = null,
    department_id = excluded.department_id,
    school_id = excluded.school_id;

insert into app.school_memberships (uuid, school_id, user_id, status)
select fixture.membership_uuid, school.id, users.id, 'active'
from (values
    ('a0000000-0000-4000-8000-000000000001'::uuid, '10000000-0000-4000-8000-000000000001'::uuid, '90000000-0000-4000-8000-000000000001'::uuid),
    ('a0000000-0000-4000-8000-000000000002'::uuid, '10000000-0000-4000-8000-000000000010'::uuid, '90000000-0000-4000-8000-000000000002'::uuid)
) as fixture(membership_uuid, school_uuid, user_uuid)
join app.schools school on school.uuid = fixture.school_uuid
join app.users users on users.uuid = fixture.user_uuid
on conflict (school_id, user_id) do update
set status = 'active';

insert into app.membership_roles (membership_id, role_id)
select membership.id, role.id
from app.school_memberships membership
join app.users users on users.id = membership.user_id
join app.roles role on role.code in ('school_administrator', 'teacher')
where users.uuid in (
    '90000000-0000-4000-8000-000000000001'::uuid,
    '90000000-0000-4000-8000-000000000002'::uuid
)
on conflict do nothing;

insert into app.school_memberships (school_id, user_id, status)
select school.id, users.id, 'active'
from app.schools school
cross join app.users users
where school.uuid = '10000000-0000-4000-8000-000000000010'
  and users.uuid in (
      '90000000-0000-4000-8000-000000000004',
      '90000000-0000-4000-8000-000000000005',
      '90000000-0000-4000-8000-000000000006'
  )
on conflict (school_id, user_id) do nothing;

insert into app.membership_roles (membership_id, role_id)
select membership.id, role.id
from (values
    ('90000000-0000-4000-8000-000000000004'::uuid, 'viewer'),
    ('90000000-0000-4000-8000-000000000005'::uuid, 'school_scheduler'),
    ('90000000-0000-4000-8000-000000000006'::uuid, 'principal')
) as fixture(user_uuid, role_code)
join app.users users on users.uuid = fixture.user_uuid
join app.school_memberships membership on membership.user_id = users.id
join app.schools school on school.id = membership.school_id
join app.roles role on role.code = fixture.role_code
where school.uuid = '10000000-0000-4000-8000-000000000010'
on conflict do nothing;

insert into app.platform_administrators (user_id, status)
select users.id, 'active'
from app.users users
where users.uuid = '90000000-0000-4000-8000-000000000003'::uuid
on conflict (user_id) do update
set status = 'active';

insert into app.teacher_specializations (teacher_id, subject_id, school_id)
select teacher.id, subject.id, school.id
from app.teachers teacher
join app.subjects subject on subject.school_id = teacher.school_id
join app.schools school on school.id = teacher.school_id
where teacher.uuid = '30000000-0000-4000-8000-000000000001'::uuid
  and subject.uuid = '20000000-0000-4000-8000-000000000002'::uuid
on conflict do nothing;

insert into app.teacher_specializations (teacher_id, subject_id, school_id)
select teacher.id, subject.id, school.id
from app.teachers teacher
join app.subjects subject on subject.school_id = teacher.school_id
join app.schools school on school.id = teacher.school_id
where teacher.uuid = '30000000-0000-4000-8000-000000000010'::uuid
  and subject.uuid = '20000000-0000-4000-8000-000000000011'::uuid
on conflict do nothing;

insert into app.teacher_specializations (teacher_id, subject_id, school_id)
select teacher.id, subject.id, school.id
from app.teachers teacher
join app.subjects subject on subject.school_id = teacher.school_id
join app.schools school on school.id = teacher.school_id
where teacher.uuid = '30000000-0000-4000-8000-000000000011'::uuid
  and subject.uuid = '20000000-0000-4000-8000-000000000011'::uuid
on conflict do nothing;

insert into app.schedule_shifts (uuid, school_id, academic_term_id, name, code, starts_at_minute, ends_at_minute, is_active)
select '60000000-0000-4000-8000-000000000001'::uuid, school.id, term.id, 'Regular Shift', 'REG-1', 420, 510, true
from app.schools school
join app.academic_terms term on term.school_id = school.id
where school.uuid = '10000000-0000-4000-8000-000000000001'::uuid
  and term.uuid = '10000000-0000-4000-8000-000000000003'::uuid
on conflict (uuid) do update
set is_active = true,
    archived_at = null;

insert into app.schedule_time_slots (uuid, school_id, academic_term_id, shift_id, day_of_week, sequence, label, starts_at_minute, ends_at_minute, slot_type, is_active)
select fixture.slot_uuid, school.id, term.id, shift.id, 1, fixture.sequence, fixture.label, fixture.starts_at, fixture.ends_at, 'instructional', true
from (values
    ('70000000-0000-4000-8000-000000000001'::uuid, 1::smallint, 'Period 1', 420::smallint, 465::smallint),
    ('70000000-0000-4000-8000-000000000002'::uuid, 2::smallint, 'Period 2', 465::smallint, 510::smallint)
) as fixture(slot_uuid, sequence, label, starts_at, ends_at)
cross join app.schools school
join app.academic_terms term on term.school_id = school.id
join app.schedule_shifts shift on shift.academic_term_id = term.id
where school.uuid = '10000000-0000-4000-8000-000000000001'::uuid
  and term.uuid = '10000000-0000-4000-8000-000000000003'::uuid
  and shift.uuid = '60000000-0000-4000-8000-000000000001'::uuid
on conflict (uuid) do update
set is_active = true,
    archived_at = null;

insert into app.schedule_shifts (uuid, school_id, academic_term_id, name, code, starts_at_minute, ends_at_minute, is_active)
select '60000000-0000-4000-8000-000000000010'::uuid, school.id, term.id, 'Regular Shift', 'REG-1', 420, 510, true
from app.schools school
join app.academic_terms term on term.school_id = school.id
where school.uuid = '10000000-0000-4000-8000-000000000010'::uuid
  and term.uuid = '10000000-0000-4000-8000-000000000012'::uuid
on conflict (uuid) do update
set is_active = true,
    archived_at = null;

insert into app.schedule_time_slots (uuid, school_id, academic_term_id, shift_id, day_of_week, sequence, label, starts_at_minute, ends_at_minute, slot_type, is_active)
select fixture.slot_uuid, school.id, term.id, shift.id, 1, fixture.sequence, fixture.label, fixture.starts_at, fixture.ends_at, 'instructional', true
from (values
    ('70000000-0000-4000-8000-000000000010'::uuid, 1::smallint, 'Period 1', 420::smallint, 465::smallint),
    ('70000000-0000-4000-8000-000000000011'::uuid, 2::smallint, 'Period 2', 465::smallint, 510::smallint)
) as fixture(slot_uuid, sequence, label, starts_at, ends_at)
cross join app.schools school
join app.academic_terms term on term.school_id = school.id
join app.schedule_shifts shift on shift.academic_term_id = term.id
where school.uuid = '10000000-0000-4000-8000-000000000010'::uuid
  and term.uuid = '10000000-0000-4000-8000-000000000012'::uuid
  and shift.uuid = '60000000-0000-4000-8000-000000000010'::uuid
on conflict (uuid) do update
set is_active = true,
    archived_at = null;

insert into app.schedule_time_slots (uuid, school_id, academic_term_id, shift_id, day_of_week, sequence, label, starts_at_minute, ends_at_minute, slot_type, is_active)
select fixture.slot_uuid, school.id, term.id, shift.id, 2, fixture.sequence, fixture.label, fixture.starts_at, fixture.ends_at, 'instructional', true
from (values
    ('70000000-0000-4000-8000-000000000012'::uuid, 1::smallint, 'Period 1 - Day 2', 420::smallint, 465::smallint),
    ('70000000-0000-4000-8000-000000000013'::uuid, 2::smallint, 'Period 2 - Day 2', 465::smallint, 510::smallint)
) as fixture(slot_uuid, sequence, label, starts_at, ends_at)
cross join app.schools school
join app.academic_terms term on term.school_id = school.id
join app.schedule_shifts shift on shift.academic_term_id = term.id
where school.uuid = '10000000-0000-4000-8000-000000000010'::uuid
  and term.uuid = '10000000-0000-4000-8000-000000000012'::uuid
  and shift.uuid = '60000000-0000-4000-8000-000000000010'::uuid
on conflict (uuid) do update
set is_active = true,
    archived_at = null;

insert into app.section_shift_assignments (school_id, school_year_id, academic_term_id, section_id, shift_id)
select school.id, school_year.id, term.id, section.id, shift.id
from app.schools school
join app.school_years school_year on school_year.school_id = school.id
join app.academic_terms term on term.school_id = school.id and term.school_year_id = school_year.id
join app.sections section on section.school_id = school.id and section.school_year_id = school_year.id
join app.schedule_shifts shift on shift.academic_term_id = term.id
where school.uuid = '10000000-0000-4000-8000-000000000010'::uuid
  and school_year.uuid = '10000000-0000-4000-8000-000000000011'::uuid
  and term.uuid = '10000000-0000-4000-8000-000000000012'::uuid
  and section.uuid = '40000000-0000-4000-8000-000000000010'::uuid
  and shift.uuid = '60000000-0000-4000-8000-000000000010'::uuid
on conflict (academic_term_id, section_id) do update
set school_id = excluded.school_id,
    school_year_id = excluded.school_year_id,
    shift_id = excluded.shift_id;

insert into app.schedule_time_slots (uuid, school_id, academic_term_id, shift_id, day_of_week, sequence, label, starts_at_minute, ends_at_minute, slot_type, is_active)
select fixture.slot_uuid, school.id, term.id, shift.id, 2, fixture.sequence, fixture.label, fixture.starts_at, fixture.ends_at, 'instructional', true
from (values
    ('70000000-0000-4000-8000-000000000003'::uuid, 1::smallint, 'Period 1 - Day 2', 420::smallint, 465::smallint),
    ('70000000-0000-4000-8000-000000000004'::uuid, 2::smallint, 'Period 2 - Day 2', 465::smallint, 510::smallint)
) as fixture(slot_uuid, sequence, label, starts_at, ends_at)
cross join app.schools school
join app.academic_terms term on term.school_id = school.id
join app.schedule_shifts shift on shift.academic_term_id = term.id
where school.uuid = '10000000-0000-4000-8000-000000000001'::uuid
  and term.uuid = '10000000-0000-4000-8000-000000000003'::uuid
  and shift.uuid = '60000000-0000-4000-8000-000000000001'::uuid
on conflict (uuid) do update
set is_active = true,
    archived_at = null;

insert into app.section_shift_assignments (school_id, school_year_id, academic_term_id, section_id, shift_id)
select school.id, school_year.id, term.id, section.id, shift.id
from app.schools school
join app.school_years school_year on school_year.school_id = school.id
join app.academic_terms term on term.school_id = school.id and term.school_year_id = school_year.id
join app.sections section on section.school_id = school.id
    and section.school_year_id = school_year.id
join app.schedule_shifts shift on shift.academic_term_id = term.id
where school.uuid = '10000000-0000-4000-8000-000000000001'::uuid
  and school_year.uuid = '10000000-0000-4000-8000-000000000002'::uuid
  and term.uuid = '10000000-0000-4000-8000-000000000003'::uuid
  and section.uuid = '40000000-0000-4000-8000-000000000001'::uuid
  and shift.uuid = '60000000-0000-4000-8000-000000000001'::uuid
on conflict (academic_term_id, section_id) do update
set school_id = excluded.school_id,
    school_year_id = excluded.school_year_id,
    shift_id = excluded.shift_id;

insert into app.teacher_availability_windows (uuid, school_id, academic_term_id, teacher_id, day_of_week, starts_at_minute, ends_at_minute, availability_type)
select '80000000-0000-4000-8000-000000000001'::uuid, school.id, term.id, teacher.id, 1, 420, 510, 'available'
from app.schools school
join app.academic_terms term on term.school_id = school.id
join app.teachers teacher on teacher.school_id = school.id
where school.uuid = '10000000-0000-4000-8000-000000000001'::uuid
  and term.uuid = '10000000-0000-4000-8000-000000000003'::uuid
  and teacher.uuid = '30000000-0000-4000-8000-000000000001'::uuid
on conflict (uuid) do update
set archived_at = null;

insert into app.teacher_availability_windows (uuid, school_id, academic_term_id, teacher_id, day_of_week, starts_at_minute, ends_at_minute, availability_type)
select '80000000-0000-4000-8000-000000000010'::uuid, school.id, term.id, teacher.id, 1, 420, 510, 'available'
from app.schools school
join app.academic_terms term on term.school_id = school.id
join app.teachers teacher on teacher.school_id = school.id
where school.uuid = '10000000-0000-4000-8000-000000000010'::uuid
  and term.uuid = '10000000-0000-4000-8000-000000000012'::uuid
  and teacher.uuid = '30000000-0000-4000-8000-000000000010'::uuid
on conflict (uuid) do update
set archived_at = null;

insert into app.teacher_availability_windows (uuid, school_id, academic_term_id, teacher_id, day_of_week, starts_at_minute, ends_at_minute, availability_type)
select '80000000-0000-4000-8000-000000000011'::uuid, school.id, term.id, teacher.id, 2, 420, 510, 'available'
from app.schools school
join app.academic_terms term on term.school_id = school.id
join app.teachers teacher on teacher.school_id = school.id
where school.uuid = '10000000-0000-4000-8000-000000000010'::uuid
  and term.uuid = '10000000-0000-4000-8000-000000000012'::uuid
  and teacher.uuid = '30000000-0000-4000-8000-000000000010'::uuid
on conflict (uuid) do update
set archived_at = null;

insert into app.teacher_availability_windows (uuid, school_id, academic_term_id, teacher_id, day_of_week, starts_at_minute, ends_at_minute, availability_type)
select '80000000-0000-4000-8000-000000000002'::uuid, school.id, term.id, teacher.id, 2, 420, 510, 'available'
from app.schools school
join app.academic_terms term on term.school_id = school.id
join app.teachers teacher on teacher.school_id = school.id
where school.uuid = '10000000-0000-4000-8000-000000000001'::uuid
  and term.uuid = '10000000-0000-4000-8000-000000000003'::uuid
  and teacher.uuid = '30000000-0000-4000-8000-000000000001'::uuid
on conflict (uuid) do update
set archived_at = null;

insert into app.teaching_assignments (
    uuid, school_id, "SchoolYearId", academic_term_id, teacher_id, subject_id, section_id,
    meetings_per_week, meeting_duration_minutes, required_instructional_minutes,
    consecutive_periods, required_room_type, is_locked, is_active
)
select '90000000-0000-4000-8000-000000000001'::uuid, school.id, school_year.id, term.id,
    teacher.id, subject.id, section.id, 1, 90, 90, 2, 'classroom', false, true
from app.schools school
join app.school_years school_year on school_year.school_id = school.id
join app.academic_terms term on term.school_id = school.id and term.school_year_id = school_year.id
join app.teachers teacher on teacher.school_id = school.id
join app.subjects subject on subject.school_id = school.id
join app.sections section on section.school_year_id = school_year.id
where school.uuid = '10000000-0000-4000-8000-000000000001'::uuid
  and school_year.uuid = '10000000-0000-4000-8000-000000000002'::uuid
  and term.uuid = '10000000-0000-4000-8000-000000000003'::uuid
  and teacher.uuid = '30000000-0000-4000-8000-000000000001'::uuid
  and subject.uuid = '20000000-0000-4000-8000-000000000002'::uuid
  and section.uuid = '40000000-0000-4000-8000-000000000001'::uuid
on conflict (uuid) do update
set is_active = true,
    archived_at = null;

insert into app.teaching_assignments (
    uuid, school_id, "SchoolYearId", academic_term_id, teacher_id, subject_id, section_id,
    meetings_per_week, meeting_duration_minutes, required_instructional_minutes,
    consecutive_periods, required_room_type, is_locked, is_active
)
select '90000000-0000-4000-8000-000000000010'::uuid, school.id, school_year.id, term.id,
    teacher.id, subject.id, section.id, 1, 90, 90, 2, 'classroom', false, true
from app.schools school
join app.school_years school_year on school_year.school_id = school.id
join app.academic_terms term on term.school_id = school.id and term.school_year_id = school_year.id
join app.teachers teacher on teacher.school_id = school.id
join app.subjects subject on subject.school_id = school.id
join app.sections section on section.school_id = school.id and section.school_year_id = school_year.id
where school.uuid = '10000000-0000-4000-8000-000000000010'::uuid
  and school_year.uuid = '10000000-0000-4000-8000-000000000011'::uuid
  and term.uuid = '10000000-0000-4000-8000-000000000012'::uuid
  and teacher.uuid = '30000000-0000-4000-8000-000000000010'::uuid
  and subject.uuid = '20000000-0000-4000-8000-000000000011'::uuid
  and section.uuid = '40000000-0000-4000-8000-000000000010'::uuid
on conflict (uuid) do update
set is_active = true,
    archived_at = null;

commit;
