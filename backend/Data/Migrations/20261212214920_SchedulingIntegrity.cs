using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClassPilot.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class SchedulingIntegrity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_schedule_resource_bookings",
                schema: "app",
                table: "schedule_resource_bookings");

            migrationBuilder.AddColumn<long>(
                name: "input_revision",
                schema: "app",
                table: "schedule_versions",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "input_revision",
                schema: "app",
                table: "schedule_generation_jobs",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "use_advanced_solver",
                schema: "app",
                table: "schedule_generation_jobs",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<long>(
                name: "scheduling_input_revision",
                schema: "app",
                table: "academic_terms",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddPrimaryKey(
                name: "PK_schedule_resource_bookings",
                schema: "app",
                table: "schedule_resource_bookings",
                columns: new[] { "schedule_entry_id", "resource_kind", "resource_id" });

            migrationBuilder.Sql("""
                ALTER TABLE app.schedule_resource_bookings DROP CONSTRAINT ex_schedule_resource_bookings_no_overlap;

                CREATE FUNCTION app.refresh_schedule_bookings(entry app.schedule_entries) RETURNS void
                LANGUAGE sql SET search_path = pg_catalog AS $$
                    DELETE FROM app.schedule_resource_bookings WHERE schedule_entry_id = entry.id;
                    INSERT INTO app.schedule_resource_bookings
                        (schedule_entry_id, resource_kind, resource_id, school_id, schedule_version_id, day_of_week, minute_range)
                    SELECT entry.id, resource.kind, resource.id, entry.school_id, entry.schedule_version_id,
                           entry.day_of_week, int4range(entry.starts_at_minute, entry.ends_at_minute, '[)')
                    FROM app.teaching_assignments assignment
                    CROSS JOIN LATERAL (
                        SELECT 'teacher' AS kind, assignment.teacher_id AS id
                        UNION ALL SELECT 'room', entry.room_id
                        UNION ALL SELECT 'section', assignment.section_id WHERE assignment.section_id IS NOT NULL
                        UNION ALL SELECT 'learning_group', assignment.learning_group_id WHERE assignment.learning_group_id IS NOT NULL
                        UNION ALL SELECT 'section', member.section_id FROM app.learning_group_sections member
                            WHERE member.school_id = entry.school_id AND member.learning_group_id = assignment.learning_group_id
                    ) resource
                    WHERE assignment.school_id = entry.school_id AND assignment.id = entry.teaching_assignment_id;
                $$;

                SELECT app.refresh_schedule_bookings(entry) FROM app.schedule_entries entry;

                ALTER TABLE app.schedule_resource_bookings ADD CONSTRAINT ex_schedule_resource_bookings_no_overlap
                    EXCLUDE USING gist (schedule_version_id WITH =, resource_kind WITH =, resource_id WITH =,
                        day_of_week WITH =, minute_range WITH &&) DEFERRABLE INITIALLY DEFERRED;

                CREATE FUNCTION app.sync_schedule_bookings() RETURNS trigger
                LANGUAGE plpgsql SET search_path = pg_catalog AS $$
                BEGIN
                    PERFORM app.refresh_schedule_bookings(NEW);
                    RETURN NEW;
                END;
                $$;
                CREATE TRIGGER sync_schedule_bookings AFTER INSERT OR UPDATE OF teaching_assignment_id, room_id,
                    schedule_time_slot_id, day_of_week, starts_at_minute, ends_at_minute ON app.schedule_entries
                    FOR EACH ROW EXECUTE FUNCTION app.sync_schedule_bookings();

                CREATE FUNCTION app.protect_published_schedule_entries() RETURNS trigger
                LANGUAGE plpgsql SET search_path = pg_catalog AS $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM app.schedule_versions version
                        WHERE version.id IN (OLD.schedule_version_id, NEW.schedule_version_id)
                          AND version.status IN ('published', 'archived') FOR SHARE) THEN
                        RAISE EXCEPTION 'Published schedule entries are immutable.' USING ERRCODE = '23514';
                    END IF;
                    RETURN CASE WHEN TG_OP = 'DELETE' THEN OLD ELSE NEW END;
                END;
                $$;
                CREATE TRIGGER protect_published_schedule_entries BEFORE INSERT OR UPDATE OR DELETE ON app.schedule_entries
                    FOR EACH ROW EXECUTE FUNCTION app.protect_published_schedule_entries();

                CREATE FUNCTION app.protect_schedule_uuid() RETURNS trigger
                LANGUAGE plpgsql SET search_path = pg_catalog AS $$
                BEGIN
                    IF NEW.uuid IS DISTINCT FROM OLD.uuid THEN
                        RAISE EXCEPTION 'Schedule UUIDs are immutable.' USING ERRCODE = '23514';
                    END IF;
                    RETURN NEW;
                END;
                $$;
                CREATE TRIGGER protect_schedule_uuid BEFORE UPDATE OF uuid ON app.schedule_versions
                    FOR EACH ROW EXECUTE FUNCTION app.protect_schedule_uuid();
                CREATE TRIGGER protect_schedule_uuid BEFORE UPDATE OF uuid ON app.schedule_entries
                    FOR EACH ROW EXECUTE FUNCTION app.protect_schedule_uuid();
                CREATE TRIGGER protect_schedule_uuid BEFORE UPDATE OF uuid ON app.schedule_generation_jobs
                    FOR EACH ROW EXECUTE FUNCTION app.protect_schedule_uuid();

                CREATE FUNCTION app.bump_scheduling_input_revision() RETURNS trigger
                LANGUAGE plpgsql SET search_path = pg_catalog AS $$
                DECLARE
                    previous_row jsonb := to_jsonb(OLD);
                    current_row jsonb := to_jsonb(NEW);
                BEGIN
                    IF TG_OP = 'UPDATE' AND previous_row - 'updated_at' = current_row - 'updated_at' THEN
                        RETURN NULL;
                    END IF;
                    UPDATE app.academic_terms AS term SET scheduling_input_revision = term.scheduling_input_revision + 1
                    WHERE term.id IN (
                        SELECT candidate.id FROM app.academic_terms candidate
                        JOIN (VALUES (previous_row), (current_row)) AS changed(row_data)
                          ON candidate.school_id = (changed.row_data->>'school_id')::bigint
                          AND (TG_ARGV[0] = 'school' OR
                              (TG_ARGV[0] = 'term' AND candidate.id = (changed.row_data->>'academic_term_id')::bigint) OR
                              (TG_ARGV[0] = 'year' AND candidate.school_year_id = (changed.row_data->>'school_year_id')::bigint))
                        ORDER BY candidate.id FOR UPDATE OF candidate
                    );
                    RETURN NULL;
                END;
                $$;

                CREATE TRIGGER scheduling_revision AFTER INSERT OR UPDATE OR DELETE ON app.schedule_shifts
                    FOR EACH ROW EXECUTE FUNCTION app.bump_scheduling_input_revision('term');
                CREATE TRIGGER scheduling_revision AFTER INSERT OR UPDATE OR DELETE ON app.schedule_time_slots
                    FOR EACH ROW EXECUTE FUNCTION app.bump_scheduling_input_revision('term');
                CREATE TRIGGER scheduling_revision AFTER INSERT OR UPDATE OR DELETE ON app.section_shift_assignments
                    FOR EACH ROW EXECUTE FUNCTION app.bump_scheduling_input_revision('term');
                CREATE TRIGGER scheduling_revision AFTER INSERT OR UPDATE OR DELETE ON app.teacher_availability_windows
                    FOR EACH ROW EXECUTE FUNCTION app.bump_scheduling_input_revision('term');
                CREATE TRIGGER scheduling_revision AFTER INSERT OR UPDATE OR DELETE ON app.teaching_assignments
                    FOR EACH ROW EXECUTE FUNCTION app.bump_scheduling_input_revision('term');
                CREATE TRIGGER scheduling_revision AFTER INSERT OR UPDATE OR DELETE ON app.academic_term_policy_profiles
                    FOR EACH ROW EXECUTE FUNCTION app.bump_scheduling_input_revision('term');
                CREATE TRIGGER scheduling_revision AFTER INSERT OR UPDATE OR DELETE ON app.scheduling_policy_profiles
                    FOR EACH ROW EXECUTE FUNCTION app.bump_scheduling_input_revision('school');
                CREATE TRIGGER scheduling_revision AFTER INSERT OR UPDATE OR DELETE ON app.teacher_specializations
                    FOR EACH ROW EXECUTE FUNCTION app.bump_scheduling_input_revision('school');
                CREATE TRIGGER scheduling_revision AFTER INSERT OR UPDATE OF is_active, archived_at,
                    max_daily_minutes, max_weekly_minutes OR DELETE ON app.teachers
                    FOR EACH ROW EXECUTE FUNCTION app.bump_scheduling_input_revision('school');
                CREATE TRIGGER scheduling_revision AFTER INSERT OR UPDATE OF is_active, capacity, room_type OR DELETE ON app.rooms
                    FOR EACH ROW EXECUTE FUNCTION app.bump_scheduling_input_revision('school');
                CREATE TRIGGER scheduling_revision AFTER INSERT OR UPDATE OF is_active, required_room_type OR DELETE ON app.subjects
                    FOR EACH ROW EXECUTE FUNCTION app.bump_scheduling_input_revision('school');
                CREATE TRIGGER scheduling_revision AFTER INSERT OR UPDATE OF is_active, student_count, school_year_id OR DELETE ON app.sections
                    FOR EACH ROW EXECUTE FUNCTION app.bump_scheduling_input_revision('year');
                CREATE TRIGGER scheduling_revision AFTER INSERT OR UPDATE OR DELETE ON app.learning_groups
                    FOR EACH ROW EXECUTE FUNCTION app.bump_scheduling_input_revision('year');
                CREATE TRIGGER scheduling_revision AFTER INSERT OR UPDATE OR DELETE ON app.learning_group_sections
                    FOR EACH ROW EXECUTE FUNCTION app.bump_scheduling_input_revision('year');

                CREATE FUNCTION app.bump_term_date_revision() RETURNS trigger
                LANGUAGE plpgsql SET search_path = pg_catalog AS $$
                BEGIN
                    NEW.scheduling_input_revision := OLD.scheduling_input_revision + 1;
                    RETURN NEW;
                END;
                $$;
                CREATE TRIGGER scheduling_date_revision BEFORE UPDATE OF school_year_id, starts_on, ends_on, archived_at
                    ON app.academic_terms FOR EACH ROW
                    WHEN ((OLD.school_year_id, OLD.starts_on, OLD.ends_on, OLD.archived_at)
                        IS DISTINCT FROM (NEW.school_year_id, NEW.starts_on, NEW.ends_on, NEW.archived_at))
                    EXECUTE FUNCTION app.bump_term_date_revision();
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_schedule_resource_bookings_schedule_entries_schedule_entry_~",
                schema: "app",
                table: "schedule_resource_bookings");

            migrationBuilder.DropIndex(
                name: "IX_schedule_resource_bookings_school_id_schedule_version_id",
                schema: "app",
                table: "schedule_resource_bookings");

            migrationBuilder.DropIndex(
                name: "IX_schedule_entries_school_id_schedule_version_id",
                schema: "app",
                table: "schedule_entries");

            migrationBuilder.AddUniqueConstraint(
                name: "AK_sections_school_id_id",
                schema: "app",
                table: "sections",
                columns: new[] { "school_id", "id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_schedule_entries_school_id_schedule_version_id_id",
                schema: "app",
                table: "schedule_entries",
                columns: new[] { "school_id", "schedule_version_id", "id" });

            migrationBuilder.CreateIndex(
                name: "IX_schedule_resource_bookings_school_id_schedule_version_id_sc~",
                schema: "app",
                table: "schedule_resource_bookings",
                columns: new[] { "school_id", "schedule_version_id", "schedule_entry_id" });

            migrationBuilder.CreateIndex(
                name: "IX_schedule_generation_jobs_school_id_scope_learning_group_id",
                schema: "app",
                table: "schedule_generation_jobs",
                columns: new[] { "school_id", "scope_learning_group_id" });

            migrationBuilder.CreateIndex(
                name: "IX_schedule_generation_jobs_school_id_scope_section_id",
                schema: "app",
                table: "schedule_generation_jobs",
                columns: new[] { "school_id", "scope_section_id" });

            migrationBuilder.CreateIndex(
                name: "IX_schedule_generation_jobs_school_id_scope_teacher_id",
                schema: "app",
                table: "schedule_generation_jobs",
                columns: new[] { "school_id", "scope_teacher_id" });

            migrationBuilder.AddForeignKey(
                name: "FK_schedule_generation_jobs_learning_groups_school_id_scope_le~",
                schema: "app",
                table: "schedule_generation_jobs",
                columns: new[] { "school_id", "scope_learning_group_id" },
                principalSchema: "app",
                principalTable: "learning_groups",
                principalColumns: new[] { "school_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_schedule_generation_jobs_sections_school_id_scope_section_id",
                schema: "app",
                table: "schedule_generation_jobs",
                columns: new[] { "school_id", "scope_section_id" },
                principalSchema: "app",
                principalTable: "sections",
                principalColumns: new[] { "school_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_schedule_generation_jobs_teachers_school_id_scope_teacher_id",
                schema: "app",
                table: "schedule_generation_jobs",
                columns: new[] { "school_id", "scope_teacher_id" },
                principalSchema: "app",
                principalTable: "teachers",
                principalColumns: new[] { "school_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_schedule_resource_bookings_schedule_entries_school_id_sched~",
                schema: "app",
                table: "schedule_resource_bookings",
                columns: new[] { "school_id", "schedule_version_id", "schedule_entry_id" },
                principalSchema: "app",
                principalTable: "schedule_entries",
                principalColumns: new[] { "school_id", "schedule_version_id", "id" },
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_schedule_generation_jobs_learning_groups_school_id_scope_le~",
                schema: "app",
                table: "schedule_generation_jobs");

            migrationBuilder.DropForeignKey(
                name: "FK_schedule_generation_jobs_sections_school_id_scope_section_id",
                schema: "app",
                table: "schedule_generation_jobs");

            migrationBuilder.DropForeignKey(
                name: "FK_schedule_generation_jobs_teachers_school_id_scope_teacher_id",
                schema: "app",
                table: "schedule_generation_jobs");

            migrationBuilder.DropForeignKey(
                name: "FK_schedule_resource_bookings_schedule_entries_school_id_sched~",
                schema: "app",
                table: "schedule_resource_bookings");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_sections_school_id_id",
                schema: "app",
                table: "sections");

            migrationBuilder.DropIndex(
                name: "IX_schedule_resource_bookings_school_id_schedule_version_id_sc~",
                schema: "app",
                table: "schedule_resource_bookings");

            migrationBuilder.DropIndex(
                name: "IX_schedule_generation_jobs_school_id_scope_learning_group_id",
                schema: "app",
                table: "schedule_generation_jobs");

            migrationBuilder.DropIndex(
                name: "IX_schedule_generation_jobs_school_id_scope_section_id",
                schema: "app",
                table: "schedule_generation_jobs");

            migrationBuilder.DropIndex(
                name: "IX_schedule_generation_jobs_school_id_scope_teacher_id",
                schema: "app",
                table: "schedule_generation_jobs");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_schedule_entries_school_id_schedule_version_id_id",
                schema: "app",
                table: "schedule_entries");

            migrationBuilder.CreateIndex(
                name: "IX_schedule_resource_bookings_school_id_schedule_version_id",
                schema: "app",
                table: "schedule_resource_bookings",
                columns: new[] { "school_id", "schedule_version_id" });

            migrationBuilder.CreateIndex(
                name: "IX_schedule_entries_school_id_schedule_version_id",
                schema: "app",
                table: "schedule_entries",
                columns: new[] { "school_id", "schedule_version_id" });

            migrationBuilder.AddForeignKey(
                name: "FK_schedule_resource_bookings_schedule_entries_schedule_entry_~",
                schema: "app",
                table: "schedule_resource_bookings",
                column: "schedule_entry_id",
                principalSchema: "app",
                principalTable: "schedule_entries",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.Sql("""
                DROP FUNCTION app.bump_term_date_revision() CASCADE;
                DROP FUNCTION app.bump_scheduling_input_revision() CASCADE;
                DROP FUNCTION app.protect_schedule_uuid() CASCADE;
                DROP FUNCTION app.protect_published_schedule_entries() CASCADE;
                DROP FUNCTION app.sync_schedule_bookings() CASCADE;
                DROP FUNCTION app.refresh_schedule_bookings(app.schedule_entries);
                ALTER TABLE app.schedule_resource_bookings DROP CONSTRAINT ex_schedule_resource_bookings_no_overlap;
                DELETE FROM app.schedule_resource_bookings booking USING app.schedule_resource_bookings duplicate
                    WHERE booking.schedule_entry_id = duplicate.schedule_entry_id
                      AND booking.resource_kind = duplicate.resource_kind AND booking.resource_id > duplicate.resource_id;
                ALTER TABLE app.schedule_resource_bookings ADD CONSTRAINT ex_schedule_resource_bookings_no_overlap
                    EXCLUDE USING gist (schedule_version_id WITH =, resource_kind WITH =, resource_id WITH =,
                        day_of_week WITH =, minute_range WITH &&);
                """);
            migrationBuilder.DropPrimaryKey(
                name: "PK_schedule_resource_bookings",
                schema: "app",
                table: "schedule_resource_bookings");

            migrationBuilder.DropColumn(
                name: "input_revision",
                schema: "app",
                table: "schedule_versions");

            migrationBuilder.DropColumn(
                name: "input_revision",
                schema: "app",
                table: "schedule_generation_jobs");

            migrationBuilder.DropColumn(
                name: "use_advanced_solver",
                schema: "app",
                table: "schedule_generation_jobs");

            migrationBuilder.DropColumn(
                name: "scheduling_input_revision",
                schema: "app",
                table: "academic_terms");

            migrationBuilder.AddPrimaryKey(
                name: "PK_schedule_resource_bookings",
                schema: "app",
                table: "schedule_resource_bookings",
                columns: new[] { "schedule_entry_id", "resource_kind" });
        }
    }
}
