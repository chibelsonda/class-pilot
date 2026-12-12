using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClassPilot.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class NormalizeSectionGradeLevels : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "grade_level_id",
                schema: "app",
                table: "sections",
                type: "bigint",
                nullable: true);

            migrationBuilder.Sql("""
                INSERT INTO app.grade_levels (school_id, grade_number, label, stage)
                SELECT grades.school_id, grades.grade_number, 'Grade ' || grades.grade_number,
                    CASE WHEN grades.grade_number <= 10 THEN 'junior_high' ELSE 'senior_high' END
                FROM (
                    SELECT school.id AS school_id, supported.grade_number
                    FROM app.schools school
                    CROSS JOIN LATERAL unnest(school.supported_grade_levels) AS supported(grade_number)
                    UNION
                    SELECT section.school_id, section.grade_level
                    FROM app.sections section
                ) grades
                ON CONFLICT (school_id, grade_number) DO NOTHING;

                UPDATE app.sections section
                SET grade_level_id = grade.id
                FROM app.grade_levels grade
                WHERE grade.school_id = section.school_id AND grade.grade_number = section.grade_level;

                ALTER TABLE app.sections ALTER COLUMN grade_level_id SET NOT NULL;
                """);

            migrationBuilder.DropIndex(
                name: "IX_sections_school_year_id_grade_level_name",
                schema: "app",
                table: "sections");

            migrationBuilder.DropCheckConstraint(
                name: "ck_schools_supported_grade_levels",
                schema: "app",
                table: "schools");

            migrationBuilder.DropColumn(
                name: "grade_level",
                schema: "app",
                table: "sections");

            migrationBuilder.DropColumn(
                name: "supported_grade_levels",
                schema: "app",
                table: "schools");

            migrationBuilder.CreateIndex(
                name: "IX_sections_school_id_grade_level_id",
                schema: "app",
                table: "sections",
                columns: new[] { "school_id", "grade_level_id" });

            migrationBuilder.CreateIndex(
                name: "IX_sections_school_year_id_grade_level_id_name",
                schema: "app",
                table: "sections",
                columns: new[] { "school_year_id", "grade_level_id", "name" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_grade_levels_grade_number",
                schema: "app",
                table: "grade_levels",
                sql: "grade_number BETWEEN 7 AND 12");

            migrationBuilder.AddForeignKey(
                name: "FK_grade_levels_schools_school_id",
                schema: "app",
                table: "grade_levels",
                column: "school_id",
                principalSchema: "app",
                principalTable: "schools",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_sections_grade_levels_school_id_grade_level_id",
                schema: "app",
                table: "sections",
                columns: new[] { "school_id", "grade_level_id" },
                principalSchema: "app",
                principalTable: "grade_levels",
                principalColumns: new[] { "school_id", "id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.Sql("""
                CREATE FUNCTION app.protect_grade_level_identity() RETURNS trigger
                LANGUAGE plpgsql SET search_path = pg_catalog AS $$
                BEGIN
                    IF (NEW.uuid, NEW.school_id, NEW.grade_number)
                        IS DISTINCT FROM (OLD.uuid, OLD.school_id, OLD.grade_number) THEN
                        RAISE EXCEPTION 'Grade level identity is immutable.' USING ERRCODE = '23514';
                    END IF;
                    RETURN NEW;
                END;
                $$;

                CREATE TRIGGER protect_grade_level_identity
                BEFORE UPDATE OF uuid, school_id, grade_number ON app.grade_levels
                FOR EACH ROW EXECUTE FUNCTION app.protect_grade_level_identity();

                CREATE FUNCTION app.require_active_section_grade() RETURNS trigger
                LANGUAGE plpgsql SET search_path = pg_catalog AS $$
                BEGIN
                    IF TG_OP = 'UPDATE' THEN
                        IF (NEW.school_id, NEW.school_year_id, NEW.grade_level_id)
                            IS NOT DISTINCT FROM (OLD.school_id, OLD.school_year_id, OLD.grade_level_id) THEN
                            RETURN NEW;
                        END IF;
                    END IF;
                    PERFORM 1 FROM app.grade_levels grade
                    WHERE grade.school_id = NEW.school_id AND grade.id = NEW.grade_level_id
                        AND grade.is_active AND grade.archived_at IS NULL
                    FOR SHARE;
                    IF NOT FOUND THEN
                        RAISE EXCEPTION 'Select an active grade level from this school.'
                            USING ERRCODE = '23514', CONSTRAINT = 'ck_sections_active_grade';
                    END IF;
                    RETURN NEW;
                END;
                $$;

                CREATE TRIGGER require_active_section_grade
                BEFORE INSERT OR UPDATE OF school_id, school_year_id, grade_level_id ON app.sections
                FOR EACH ROW EXECUTE FUNCTION app.require_active_section_grade();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER require_active_section_grade ON app.sections;
                DROP FUNCTION app.require_active_section_grade();
                DROP TRIGGER protect_grade_level_identity ON app.grade_levels;
                DROP FUNCTION app.protect_grade_level_identity();
                """);

            migrationBuilder.DropForeignKey(
                name: "FK_grade_levels_schools_school_id",
                schema: "app",
                table: "grade_levels");

            migrationBuilder.DropForeignKey(
                name: "FK_sections_grade_levels_school_id_grade_level_id",
                schema: "app",
                table: "sections");

            migrationBuilder.DropIndex(
                name: "IX_sections_school_id_grade_level_id",
                schema: "app",
                table: "sections");

            migrationBuilder.DropIndex(
                name: "IX_sections_school_year_id_grade_level_id_name",
                schema: "app",
                table: "sections");

            migrationBuilder.DropCheckConstraint(
                name: "ck_grade_levels_grade_number",
                schema: "app",
                table: "grade_levels");

            migrationBuilder.AddColumn<short>(
                name: "grade_level",
                schema: "app",
                table: "sections",
                type: "smallint",
                nullable: true);

            migrationBuilder.AddColumn<short[]>(
                name: "supported_grade_levels",
                schema: "app",
                table: "schools",
                type: "smallint[]",
                nullable: false,
                defaultValueSql: "ARRAY[7,8,9,10,11,12]::smallint[]");

            migrationBuilder.Sql("""
                UPDATE app.sections section
                SET grade_level = grade.grade_number
                FROM app.grade_levels grade
                WHERE grade.school_id = section.school_id AND grade.id = section.grade_level_id;

                ALTER TABLE app.sections ALTER COLUMN grade_level SET NOT NULL;

                UPDATE app.schools school
                SET supported_grade_levels = active.numbers
                FROM (
                    SELECT school_id, array_agg(grade_number ORDER BY grade_number) AS numbers
                    FROM app.grade_levels
                    WHERE is_active AND archived_at IS NULL
                    GROUP BY school_id
                ) active
                WHERE school.id = active.school_id;
                """);

            migrationBuilder.DropColumn(
                name: "grade_level_id",
                schema: "app",
                table: "sections");

            migrationBuilder.CreateIndex(
                name: "IX_sections_school_year_id_grade_level_name",
                schema: "app",
                table: "sections",
                columns: new[] { "school_year_id", "grade_level", "name" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_schools_supported_grade_levels",
                schema: "app",
                table: "schools",
                sql: "cardinality(supported_grade_levels) > 0 AND supported_grade_levels <@ ARRAY[7,8,9,10,11,12]::smallint[]");
        }
    }
}
