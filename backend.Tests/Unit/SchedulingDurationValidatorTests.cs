using ClassPilot.Api.Features.AcademicConfiguration.Requests;
using ClassPilot.Api.Features.SchedulingInputs.Requests;

namespace ClassPilot.Api.Tests.Unit;

public sealed class SchedulingDurationValidatorTests
{
    [Theory]
    [InlineData(45)]
    [InlineData(60)]
    public void Curriculum_requirements_accept_supported_durations(int durationMinutes)
    {
        var request = new SaveCurriculumRequirementRequest(
            null,
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            durationMinutes * 5,
            5,
            durationMinutes,
            1,
            null);

        var result = new SaveCurriculumRequirementRequestValidator().Validate(request);

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(48)]
    [InlineData(75)]
    public void Teaching_assignments_reject_unsupported_durations(int durationMinutes)
    {
        var request = new SaveTeachingAssignmentRequest(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "section",
            Guid.NewGuid(),
            5,
            durationMinutes,
            durationMinutes * 5,
            1,
            "",
            null,
            false);

        var result = new SaveTeachingAssignmentRequestValidator().Validate(request);

        Assert.Contains(result.Errors, error =>
            error.ErrorMessage == "Meeting duration must be 45 or 60 minutes.");
    }
}
