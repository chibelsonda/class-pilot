using System.Net;
using System.Text.Json;
using ClassPilot.Api.Common.Exceptions;
using ClassPilot.Api.Common.Security;
using ClassPilot.Api.Data;
using ClassPilot.Api.Features.Departments.Entities;
using ClassPilot.Api.Features.Imports.Entities;
using ClassPilot.Api.Features.Imports.Requests;
using ClassPilot.Api.Features.Imports.Responses;
using ClassPilot.Api.Features.Rooms.Entities;
using ClassPilot.Api.Features.Sections.Entities;
using ClassPilot.Api.Features.Subjects.Entities;
using ClassPilot.Api.Features.Teachers.Entities;
using Microsoft.EntityFrameworkCore;

namespace ClassPilot.Api.Features.Imports.Services;

public sealed class ImportsService(AppDbContext dbContext)
{
    public async Task<IReadOnlyList<ImportJobResponse>> ListJobsAsync(
        AuthenticatedUser user, Guid schoolUuid, CancellationToken cancellationToken)
    {
        var schoolId = await RequireAccessAsync(user, schoolUuid, false, cancellationToken);
        var jobs = await dbContext.ImportJobs.AsNoTracking()
            .Where(job => job.SchoolId == schoolId.SchoolId)
            .OrderByDescending(job => job.CreatedAt).Take(25)
            .ToListAsync(cancellationToken);
        return jobs.Select(job => new ImportJobResponse(
            job.Uuid, job.ResourceType, job.FileName, job.Status, job.RowCount,
            job.ImportedCount, job.ErrorCount, ToDateTimeOffset(job.CreatedAt),
            ToNullableDateTimeOffset(job.CompletedAt))).ToArray();
    }

    public async Task<IReadOnlyList<ImportErrorResponse>> GetErrorsAsync(
        AuthenticatedUser user, Guid schoolUuid, Guid jobUuid, CancellationToken cancellationToken)
    {
        var schoolId = await RequireAccessAsync(user, schoolUuid, false, cancellationToken);
        var jobId = await dbContext.ImportJobs
            .Where(job => job.SchoolId == schoolId.SchoolId && job.Uuid == jobUuid)
            .Select(job => (long?)job.Id).SingleOrDefaultAsync(cancellationToken)
            ?? throw new AppException("Import job was not found.", HttpStatusCode.NotFound);
        var errors = await dbContext.ImportErrors.AsNoTracking()
            .Where(error => error.ImportJobId == jobId)
            .OrderBy(error => error.RowNumber).ThenBy(error => error.FieldName)
            .ToListAsync(cancellationToken);
        return errors.Select(error => new ImportErrorResponse(
            error.RowNumber, error.FieldName, error.Message, ParseRowData(error.RowData))).ToArray();
    }

    public async Task<ImportResultResponse> ImportAsync(
        AuthenticatedUser user, Guid schoolUuid, ImportSchoolDataRequest request,
        CancellationToken cancellationToken)
    {
        var access = await RequireAccessAsync(user, schoolUuid, true, cancellationToken);
        var rows = request.Rows;
        var gradeIds = request.ResourceType == "sections"
            ? await dbContext.GradeLevels.AsNoTracking()
                .Where(grade => grade.SchoolId == access.SchoolId && grade.IsActive && grade.ArchivedAt == null)
                .ToDictionaryAsync(grade => grade.GradeNumber, grade => grade.Id, cancellationToken)
            : new Dictionary<short, long>();
        var errors = await ValidateRowsAsync(access.SchoolId, request, rows, gradeIds, cancellationToken);
        var now = DateTime.UtcNow;
        var job = new ImportJob
        {
            SchoolId = access.SchoolId,
            SchoolYearId = await ResolveSchoolYearIdAsync(access.SchoolId, request.SchoolYearUuid, request.ResourceType, cancellationToken),
            ResourceType = request.ResourceType,
            FileName = string.IsNullOrWhiteSpace(request.FileName) ? "import.csv" : request.FileName.Trim()[..Math.Min(request.FileName.Trim().Length, 250)],
            Status = errors.Count == 0 ? "completed" : "failed",
            RowCount = rows.Count,
            ImportedCount = errors.Count == 0 ? rows.Count : 0,
            ErrorCount = errors.Count,
            CreatedByUserId = access.UserId,
            CreatedAt = now,
            CompletedAt = now
        };
        foreach (var error in errors)
        {
            job.Errors.Add(new ImportError
            {
                SchoolId = access.SchoolId,
                RowNumber = error.RowNumber,
                FieldName = error.FieldName,
                Message = error.Message,
                RowData = JsonSerializer.Serialize(error.RowData),
                CreatedAt = now
            });
        }
        dbContext.ImportJobs.Add(job);
        if (errors.Count == 0)
        {
            await ApplyRowsAsync(access.SchoolId, job.SchoolYearId, request.ResourceType, rows, gradeIds, now, cancellationToken);
        }
        await dbContext.SaveChangesAsync(cancellationToken);
        return new(job.Uuid, job.Status, job.RowCount, job.ImportedCount, job.ErrorCount,
            errors.Select(ToResponse).ToArray());
    }

    private async Task<List<ImportValidationError>> ValidateRowsAsync(
        long schoolId, ImportSchoolDataRequest request,
        IReadOnlyList<IReadOnlyDictionary<string, string>> rows,
        IReadOnlyDictionary<short, long> gradeIds,
        CancellationToken cancellationToken)
    {
        var errors = new List<ImportValidationError>();
        var departmentCodes = await dbContext.Departments.AsNoTracking()
            .Where(item => item.SchoolId == schoolId && item.IsActive && item.Code != null)
            .Select(item => item.Code!).ToListAsync(cancellationToken);
        var knownDepartmentCodes = departmentCodes.ToHashSet(StringComparer.OrdinalIgnoreCase);
        for (var index = 0; index < rows.Count; index++)
        {
            var row = rows[index];
            var rowNumber = index + 2;
            var field = (string key, string message) => errors.Add(new ImportValidationError(rowNumber, key, message, row));
            switch (request.ResourceType)
            {
                case "departments":
                    if (Get(row, "name").Trim().Length < 2) field("name", "Department name must contain at least two characters");
                    break;
                case "subjects":
                    if (string.IsNullOrWhiteSpace(Get(row, "code"))) field("code", "Subject code is required");
                    if (Get(row, "name").Trim().Length < 2) field("name", "Subject name is required");
                    ValidateDepartment(row, knownDepartmentCodes, field);
                    if (!string.IsNullOrWhiteSpace(Get(row, "color")) && !IsHexColor(Get(row, "color")))
                        field("color", "Color must use #RRGGBB format");
                    break;
                case "sections":
                    if (string.IsNullOrWhiteSpace(Get(row, "name"))) field("name", "Section name is required");
                    if (!short.TryParse(Get(row, "grade_level"), out var grade) || grade is < 7 or > 12)
                        field("grade_level", "Grade level must be from 7 to 12");
                    else if (!gradeIds.ContainsKey(grade))
                        field("grade_level", $"Grade {grade} must be active in this school's Grade Levels catalog");
                    if (!int.TryParse(Get(row, "student_count"), out var students) || students is < 0 or > 500)
                        field("student_count", "Student count must be from 0 to 500");
                    break;
                case "rooms":
                    if (string.IsNullOrWhiteSpace(Get(row, "code"))) field("code", "Room code is required");
                    if (Get(row, "name").Trim().Length < 2) field("name", "Room name is required");
                    if (Get(row, "room_type").Trim().Length < 2) field("room_type", "Room type is required");
                    if (!int.TryParse(Get(row, "capacity"), out var capacity) || capacity is < 1 or > 1000)
                        field("capacity", "Capacity must be from 1 to 1,000");
                    break;
                case "teachers":
                    if (string.IsNullOrWhiteSpace(Get(row, "employee_number"))) field("employee_number", "Employee number is required for safe repeat imports");
                    if (string.IsNullOrWhiteSpace(Get(row, "first_name"))) field("first_name", "First name is required");
                    if (string.IsNullOrWhiteSpace(Get(row, "last_name"))) field("last_name", "Last name is required");
                    ValidateDepartment(row, knownDepartmentCodes, field);
                    if (!string.IsNullOrWhiteSpace(Get(row, "email")) && !IsEmail(Get(row, "email")))
                        field("email", "Email address is invalid");
                    break;
                default:
                    throw new AppException("Import resource type is invalid.");
            }
        }
        return errors;
    }

    private async Task ApplyRowsAsync(long schoolId, long? schoolYearId, string resourceType,
        IReadOnlyList<IReadOnlyDictionary<string, string>> rows, IReadOnlyDictionary<short, long> gradeIds, DateTime now,
        CancellationToken cancellationToken)
    {
        foreach (var row in rows)
        {
            var departmentId = await FindDepartmentIdAsync(schoolId, Get(row, "department_code"), cancellationToken);
            switch (resourceType)
            {
                case "departments":
                    var departmentCode = Clean(Get(row, "code"));
                    var department = await dbContext.Departments.FirstOrDefaultAsync(item => item.SchoolId == schoolId
                        && item.IsActive && ((departmentCode != null && item.Code != null && item.Code.ToUpper() == departmentCode.ToUpper())
                            || (departmentCode == null && item.Name.ToLower() == Get(row, "name").Trim().ToLower())), cancellationToken);
                    if (department is null) dbContext.Departments.Add(new Department { SchoolId = schoolId, Name = Get(row, "name").Trim(), Code = departmentCode, CreatedAt = now, UpdatedAt = now });
                    else { department.Name = Get(row, "name").Trim(); department.Code = departmentCode ?? department.Code; department.UpdatedAt = now; }
                    break;
                case "subjects":
                    var subjectCode = Get(row, "code").Trim().ToUpperInvariant();
                    var subject = await dbContext.Subjects.FirstOrDefaultAsync(item => item.SchoolId == schoolId && item.Code.ToUpper() == subjectCode, cancellationToken);
                    if (subject is null) dbContext.Subjects.Add(new Subject { SchoolId = schoolId, DepartmentId = departmentId, Code = subjectCode, Name = Get(row, "name").Trim(), RequiredRoomType = Clean(Get(row, "required_room_type")), Color = Clean(Get(row, "color")) ?? "#047857", CreatedAt = now, UpdatedAt = now });
                    else { subject.DepartmentId = departmentId; subject.Name = Get(row, "name").Trim(); subject.RequiredRoomType = Clean(Get(row, "required_room_type")); subject.Color = Clean(Get(row, "color")) ?? subject.Color; subject.IsActive = true; subject.UpdatedAt = now; }
                    break;
                case "sections":
                    var sectionCode = Clean(Get(row, "code"));
                    var gradeId = gradeIds[short.Parse(Get(row, "grade_level"))];
                    var sectionName = Get(row, "name").Trim();
                    var section = await dbContext.Sections.FirstOrDefaultAsync(item =>
                        item.SchoolId == schoolId && item.SchoolYearId == schoolYearId
                        && (sectionCode != null ? item.Code == sectionCode
                            : item.Name.ToLower() == sectionName.ToLower() && item.GradeLevelId == gradeId),
                        cancellationToken);
                    if (section is null)
                    {
                        section = new Section { SchoolId = schoolId, SchoolYearId = schoolYearId!.Value, CreatedAt = now };
                        dbContext.Sections.Add(section);
                    }
                    section.Code = sectionCode ?? section.Code;
                    section.Name = sectionName;
                    section.GradeLevelId = gradeId;
                    section.StudentCount = int.Parse(Get(row, "student_count"));
                    section.IsActive = true;
                    section.UpdatedAt = now;
                    break;
                case "rooms":
                    var roomCode = Get(row, "code").Trim().ToUpperInvariant();
                    var room = await dbContext.Rooms.FirstOrDefaultAsync(item => item.SchoolId == schoolId && item.Code.ToUpper() == roomCode, cancellationToken);
                    if (room is null) dbContext.Rooms.Add(new Room { SchoolId = schoolId, Code = roomCode, Name = Get(row, "name").Trim(), RoomType = Get(row, "room_type").Trim(), Capacity = int.Parse(Get(row, "capacity")), CreatedAt = now, UpdatedAt = now });
                    else { room.Name = Get(row, "name").Trim(); room.RoomType = Get(row, "room_type").Trim(); room.Capacity = int.Parse(Get(row, "capacity")); room.IsActive = true; room.UpdatedAt = now; }
                    break;
                case "teachers":
                    var employeeNumber = Get(row, "employee_number").Trim();
                    var teacher = await dbContext.Teachers.FirstOrDefaultAsync(item => item.SchoolId == schoolId && item.EmployeeNumber == employeeNumber, cancellationToken);
                    if (teacher is null) dbContext.Teachers.Add(new Teacher { SchoolId = schoolId, DepartmentId = departmentId, EmployeeNumber = employeeNumber, FirstName = Get(row, "first_name").Trim(), MiddleName = Clean(Get(row, "middle_name")), LastName = Get(row, "last_name").Trim(), Email = Clean(Get(row, "email"))?.ToLowerInvariant(), CreatedAt = now, UpdatedAt = now });
                    else { teacher.DepartmentId = departmentId; teacher.FirstName = Get(row, "first_name").Trim(); teacher.MiddleName = Clean(Get(row, "middle_name")); teacher.LastName = Get(row, "last_name").Trim(); teacher.Email = Clean(Get(row, "email"))?.ToLowerInvariant(); teacher.IsActive = true; teacher.ArchivedAt = null; teacher.UpdatedAt = now; }
                    break;
            }
        }
    }

    private async Task<long?> ResolveSchoolYearIdAsync(long schoolId, Guid? uuid, string resourceType, CancellationToken cancellationToken)
    {
        if (resourceType != "sections") return null;
        var schoolYearId = await dbContext.SchoolYears.Where(item => item.SchoolId == schoolId && item.Uuid == uuid && item.ArchivedAt == null)
            .Select(item => (long?)item.Id).SingleOrDefaultAsync(cancellationToken);
        return schoolYearId ?? throw new AppException("Select a valid school year for section imports.");
    }

    private async Task<long?> FindDepartmentIdAsync(long schoolId, string value, CancellationToken cancellationToken) =>
        string.IsNullOrWhiteSpace(value) ? null : await dbContext.Departments
            .Where(item => item.SchoolId == schoolId && item.IsActive && item.Code != null && item.Code.ToUpper() == value.Trim().ToUpper())
            .Select(item => (long?)item.Id).FirstOrDefaultAsync(cancellationToken);

    private async Task<ImportAccess> RequireAccessAsync(AuthenticatedUser user, Guid schoolUuid, bool manage, CancellationToken cancellationToken)
    {
        var membership = await dbContext.SchoolMemberships
            .Where(item => item.User.Uuid == user.UserId && item.Status == "active" && item.School.Uuid == schoolUuid && item.School.Status == "active")
            .Where(item => item.MembershipRoles.Any(role => manage
                ? role.Role.Code == "school_administrator" || role.Role.Code == "school_scheduler"
                : role.Role.Code == "school_administrator" || role.Role.Code == "school_scheduler" || role.Role.Code == "principal"))
            .Select(item => new ImportAccess(item.SchoolId, item.UserId)).SingleOrDefaultAsync(cancellationToken);
        return membership ?? throw new AppException("You are not authorized to access imports for this school.", HttpStatusCode.Forbidden);
    }

    private static void ValidateDepartment(IReadOnlyDictionary<string, string> row, HashSet<string> knownCodes, Action<string, string> error)
    { if (!string.IsNullOrWhiteSpace(Get(row, "department_code")) && !knownCodes.Contains(Get(row, "department_code").Trim())) error("department_code", "Department code was not found"); }
    private static string Get(IReadOnlyDictionary<string, string> row, string key) => row.TryGetValue(key, out var value) ? value : string.Empty;
    private static string? Clean(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static bool IsHexColor(string value) => value.Length == 7 && value[0] == '#' && value[1..].All(char.IsAsciiHexDigit);
    private static bool IsEmail(string value) => value.Contains('@') && value.Contains('.') && !value.Contains(' ');
    private static DateTimeOffset ToDateTimeOffset(DateTime value) => new(DateTime.SpecifyKind(value, DateTimeKind.Utc));
    private static DateTimeOffset? ToNullableDateTimeOffset(DateTime? value) => value is null ? null : ToDateTimeOffset(value.Value);
    private static IReadOnlyDictionary<string, JsonElement> ParseRowData(string value) => JsonDocument.Parse(value).RootElement.EnumerateObject().ToDictionary(item => item.Name, item => item.Value.Clone());
    private static ImportErrorResponse ToResponse(ImportValidationError error) => new(error.RowNumber, error.FieldName, error.Message, error.RowData.ToDictionary(item => item.Key, item => JsonSerializer.SerializeToElement(item.Value)));
    private sealed record ImportAccess(long SchoolId, long UserId);
    private sealed record ImportValidationError(int RowNumber, string? FieldName, string Message, IReadOnlyDictionary<string, string> RowData);
}
