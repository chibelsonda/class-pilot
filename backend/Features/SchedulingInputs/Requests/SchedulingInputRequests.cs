using FluentValidation;
using ClassPilot.Api.Common.Constants;

namespace ClassPilot.Api.Features.SchedulingInputs.Requests;

public sealed record SaveScheduleShiftRequest(
    string Name,
    string Code,
    short StartsAtMinute,
    short EndsAtMinute,
    Guid[] SectionUuids);

public sealed record SaveScheduleTimeSlotRequest(
    short DayOfWeek,
    short Sequence,
    string Label,
    short StartsAtMinute,
    short EndsAtMinute,
    string SlotType);

public sealed record SaveTeacherAvailabilityRequest(
    Guid TeacherUuid,
    short DayOfWeek,
    short StartsAtMinute,
    short EndsAtMinute,
    string AvailabilityType,
    string Note);

public sealed record SaveTeachingAssignmentRequest(
    Guid TeacherUuid,
    Guid SubjectUuid,
    string TargetType,
    Guid TargetUuid,
    short MeetingsPerWeek,
    int MeetingDurationMinutes,
    int RequiredInstructionalMinutes,
    short ConsecutivePeriods,
    string RequiredRoomType,
    Guid? PreferredRoomUuid,
    bool IsLocked);

public sealed record SaveTeacherLoadLimitsRequest(
    int MaxDailyMinutes,
    int MaxWeeklyMinutes,
    string OverloadAuthorizationReference);

public sealed class SaveScheduleShiftRequestValidator : AbstractValidator<SaveScheduleShiftRequest>
{
    public SaveScheduleShiftRequestValidator()
    {
        RuleFor(request => request.Name).NotEmpty().MinimumLength(2).MaximumLength(100);
        RuleFor(request => request.Code).NotEmpty().MaximumLength(30);
        RuleFor(request => request.StartsAtMinute).InclusiveBetween((short)0, (short)1439);
        RuleFor(request => request.StartsAtMinute)
            .Must(value => value % 15 == 0)
            .WithMessage("Start time must use a 15-minute increment.");
        RuleFor(request => request.EndsAtMinute).InclusiveBetween((short)1, (short)1440);
        RuleFor(request => request.EndsAtMinute)
            .Must(value => value % 15 == 0)
            .WithMessage("End time must use a 15-minute increment.");
        RuleFor(request => request.EndsAtMinute)
            .GreaterThan(request => request.StartsAtMinute)
            .WithMessage("End time must be after the start time.");
        RuleFor(request => request.SectionUuids).NotEmpty();
        RuleForEach(request => request.SectionUuids).NotEmpty();
    }
}

public sealed class SaveScheduleTimeSlotRequestValidator
    : AbstractValidator<SaveScheduleTimeSlotRequest>
{
    public SaveScheduleTimeSlotRequestValidator()
    {
        RuleFor(request => request.DayOfWeek).InclusiveBetween((short)1, (short)6);
        RuleFor(request => request.Sequence).InclusiveBetween((short)1, (short)40);
        RuleFor(request => request.Label).NotEmpty().MaximumLength(80);
        RuleFor(request => request.StartsAtMinute).InclusiveBetween((short)0, (short)1439);
        RuleFor(request => request.StartsAtMinute)
            .Must(value => value % 15 == 0)
            .WithMessage("Start time must use a 15-minute increment.");
        RuleFor(request => request.EndsAtMinute).InclusiveBetween((short)1, (short)1440);
        RuleFor(request => request.EndsAtMinute)
            .Must(value => value % 15 == 0)
            .WithMessage("End time must use a 15-minute increment.");
        RuleFor(request => request.EndsAtMinute)
            .GreaterThan(request => request.StartsAtMinute)
            .WithMessage("End time must be after the start time.");
        RuleFor(request => request.SlotType)
            .Must(value => value is "instructional" or "break" or "reserved")
            .WithMessage("Slot type must be instructional, break, or reserved.");
    }
}

public sealed class SaveTeacherAvailabilityRequestValidator
    : AbstractValidator<SaveTeacherAvailabilityRequest>
{
    public SaveTeacherAvailabilityRequestValidator()
    {
        RuleFor(request => request.TeacherUuid).NotEmpty();
        RuleFor(request => request.DayOfWeek).InclusiveBetween((short)1, (short)6);
        RuleFor(request => request.StartsAtMinute).InclusiveBetween((short)0, (short)1439);
        RuleFor(request => request.StartsAtMinute)
            .Must(value => value % 15 == 0)
            .WithMessage("Start time must use a 15-minute increment.");
        RuleFor(request => request.EndsAtMinute).InclusiveBetween((short)1, (short)1440);
        RuleFor(request => request.EndsAtMinute)
            .Must(value => value % 15 == 0)
            .WithMessage("End time must use a 15-minute increment.");
        RuleFor(request => request.EndsAtMinute)
            .GreaterThan(request => request.StartsAtMinute)
            .WithMessage("End time must be after the start time.");
        RuleFor(request => request.AvailabilityType)
            .Must(value => value is "available" or "unavailable" or "preferred")
            .WithMessage("Availability type must be available, unavailable, or preferred.");
        RuleFor(request => request.Note).MaximumLength(250);
    }
}

public sealed class SaveTeachingAssignmentRequestValidator
    : AbstractValidator<SaveTeachingAssignmentRequest>
{
    public SaveTeachingAssignmentRequestValidator()
    {
        RuleFor(request => request.TeacherUuid).NotEmpty();
        RuleFor(request => request.SubjectUuid).NotEmpty();
        RuleFor(request => request.TargetType)
            .Must(value => value is "section" or "learning_group")
            .WithMessage("Target type must be section or learning_group.");
        RuleFor(request => request.TargetUuid).NotEmpty();
        RuleFor(request => request.MeetingsPerWeek).InclusiveBetween((short)1, (short)12);
        RuleFor(request => request.MeetingDurationMinutes)
            .InclusiveBetween(15, 240)
            .Must(SchedulingDurationRules.IsSupportedMeetingDuration)
            .WithMessage(SchedulingDurationRules.SupportedMeetingDurationMessage);
        RuleFor(request => request.RequiredInstructionalMinutes).InclusiveBetween(1, 10000);
        RuleFor(request => request.ConsecutivePeriods).InclusiveBetween((short)1, (short)6);
        RuleFor(request => request.RequiredRoomType).MaximumLength(100);
    }
}

public sealed class SaveTeacherLoadLimitsRequestValidator
    : AbstractValidator<SaveTeacherLoadLimitsRequest>
{
    public SaveTeacherLoadLimitsRequestValidator()
    {
        RuleFor(request => request.MaxDailyMinutes).InclusiveBetween(30, 1440);
        RuleFor(request => request.MaxWeeklyMinutes)
            .InclusiveBetween(30, 10000)
            .GreaterThanOrEqualTo(request => request.MaxDailyMinutes)
            .WithMessage("Weekly limit cannot be below the daily limit.");
        RuleFor(request => request.OverloadAuthorizationReference).MaximumLength(250);
    }
}
