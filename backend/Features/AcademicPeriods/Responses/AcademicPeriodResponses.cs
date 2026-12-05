namespace ClassPilot.Api.Features.AcademicPeriods.Responses;

public sealed record SchoolYearResponse(
    Guid Uuid,
    Guid SchoolUuid,
    string Name,
    DateOnly StartsOn,
    DateOnly EndsOn,
    bool IsActive,
    DateTimeOffset? ArchivedAt);

public sealed record AcademicTermResponse(
    Guid Uuid,
    Guid SchoolUuid,
    Guid SchoolYearUuid,
    string Name,
    short Sequence,
    DateOnly StartsOn,
    DateOnly EndsOn,
    bool IsActive,
    DateTimeOffset? ArchivedAt);

public sealed record DepedCalendarSetupResponse(
    Guid SchoolYearUuid,
    DateOnly SchoolYearStartsOn,
    DateOnly SchoolYearEndsOn,
    int AcademicTermCount);
