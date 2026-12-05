using ClassPilot.Api.Common.Api;
using ClassPilot.Api.Common.Constants;
using ClassPilot.Api.Common.Validation;
using ClassPilot.Api.Features.SchedulingInputs.Requests;
using ClassPilot.Api.Features.SchedulingInputs.Responses;
using ClassPilot.Api.Features.SchedulingInputs.Services;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ClassPilot.Api.Features.SchedulingInputs.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/schools/{schoolUuid:guid}")]
[EnableRateLimiting(RateLimitPolicies.ApiRead)]
public sealed class SchedulingInputsController(SchedulingInputsService schedulingInputsService)
    : BaseApiController
{
    [HttpGet("academic-terms/{academicTermUuid:guid}/schedule-shifts")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<ScheduleShiftResponse>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListShifts(
        Guid schoolUuid,
        Guid academicTermUuid,
        CancellationToken cancellationToken = default)
    {
        var result = await schedulingInputsService.ListShiftsAsync(
            RequireAuthenticatedUser(), schoolUuid, academicTermUuid, cancellationToken);
        return OkResponse(result);
    }

    [HttpPost("academic-terms/{academicTermUuid:guid}/schedule-shifts")]
    [ProducesResponseType<ApiResponse<SchedulingInputMutationResponse>>(StatusCodes.Status200OK)]
    public Task<IActionResult> CreateShift(
        Guid schoolUuid,
        Guid academicTermUuid,
        [FromBody] SaveScheduleShiftRequest request,
        [FromServices] IValidator<SaveScheduleShiftRequest> validator,
        CancellationToken cancellationToken = default) =>
        SaveShift(schoolUuid, academicTermUuid, null, request, validator, cancellationToken);

    [HttpPut("academic-terms/{academicTermUuid:guid}/schedule-shifts/{shiftUuid:guid}")]
    [ProducesResponseType<ApiResponse<SchedulingInputMutationResponse>>(StatusCodes.Status200OK)]
    public Task<IActionResult> UpdateShift(
        Guid schoolUuid,
        Guid academicTermUuid,
        Guid shiftUuid,
        [FromBody] SaveScheduleShiftRequest request,
        [FromServices] IValidator<SaveScheduleShiftRequest> validator,
        CancellationToken cancellationToken = default) =>
        SaveShift(schoolUuid, academicTermUuid, shiftUuid, request, validator, cancellationToken);

    [HttpDelete("schedule-shifts/{shiftUuid:guid}")]
    public async Task<IActionResult> ArchiveShift(
        Guid schoolUuid,
        Guid shiftUuid,
        CancellationToken cancellationToken = default)
    {
        await schedulingInputsService.ArchiveShiftAsync(
            RequireAuthenticatedUser(), schoolUuid, shiftUuid, cancellationToken);
        return EmptyOkResponse("Schedule shift archived.");
    }

    [HttpGet("schedule-shifts/{shiftUuid:guid}/time-slots")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<ScheduleTimeSlotResponse>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListTimeSlots(
        Guid schoolUuid,
        Guid shiftUuid,
        CancellationToken cancellationToken = default)
    {
        var result = await schedulingInputsService.ListTimeSlotsAsync(
            RequireAuthenticatedUser(), schoolUuid, shiftUuid, cancellationToken);
        return OkResponse(result);
    }

    [HttpPost("schedule-shifts/{shiftUuid:guid}/time-slots")]
    [ProducesResponseType<ApiResponse<SchedulingInputMutationResponse>>(StatusCodes.Status200OK)]
    public Task<IActionResult> CreateTimeSlot(
        Guid schoolUuid,
        Guid shiftUuid,
        [FromBody] SaveScheduleTimeSlotRequest request,
        [FromServices] IValidator<SaveScheduleTimeSlotRequest> validator,
        CancellationToken cancellationToken = default) =>
        SaveTimeSlot(schoolUuid, shiftUuid, null, request, validator, cancellationToken);

    [HttpPut("schedule-shifts/{shiftUuid:guid}/time-slots/{timeSlotUuid:guid}")]
    [ProducesResponseType<ApiResponse<SchedulingInputMutationResponse>>(StatusCodes.Status200OK)]
    public Task<IActionResult> UpdateTimeSlot(
        Guid schoolUuid,
        Guid shiftUuid,
        Guid timeSlotUuid,
        [FromBody] SaveScheduleTimeSlotRequest request,
        [FromServices] IValidator<SaveScheduleTimeSlotRequest> validator,
        CancellationToken cancellationToken = default) =>
        SaveTimeSlot(schoolUuid, shiftUuid, timeSlotUuid, request, validator, cancellationToken);

    [HttpDelete("schedule-time-slots/{timeSlotUuid:guid}")]
    public async Task<IActionResult> ArchiveTimeSlot(
        Guid schoolUuid,
        Guid timeSlotUuid,
        CancellationToken cancellationToken = default)
    {
        await schedulingInputsService.ArchiveTimeSlotAsync(
            RequireAuthenticatedUser(), schoolUuid, timeSlotUuid, cancellationToken);
        return EmptyOkResponse("Schedule time slot archived.");
    }

    [HttpGet("academic-terms/{academicTermUuid:guid}/teacher-availability")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<TeacherAvailabilityResponse>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListAvailability(
        Guid schoolUuid, Guid academicTermUuid, CancellationToken cancellationToken = default)
    {
        var result = await schedulingInputsService.ListAvailabilityAsync(
            RequireAuthenticatedUser(), schoolUuid, academicTermUuid, cancellationToken);
        return OkResponse(result);
    }

    [HttpPost("academic-terms/{academicTermUuid:guid}/teacher-availability")]
    public Task<IActionResult> CreateAvailability(
        Guid schoolUuid, Guid academicTermUuid, [FromBody] SaveTeacherAvailabilityRequest request,
        [FromServices] IValidator<SaveTeacherAvailabilityRequest> validator,
        CancellationToken cancellationToken = default) =>
        SaveAvailability(schoolUuid, academicTermUuid, null, request, validator, cancellationToken);

    [HttpPut("academic-terms/{academicTermUuid:guid}/teacher-availability/{availabilityUuid:guid}")]
    public Task<IActionResult> UpdateAvailability(
        Guid schoolUuid, Guid academicTermUuid, Guid availabilityUuid,
        [FromBody] SaveTeacherAvailabilityRequest request,
        [FromServices] IValidator<SaveTeacherAvailabilityRequest> validator,
        CancellationToken cancellationToken = default) =>
        SaveAvailability(schoolUuid, academicTermUuid, availabilityUuid, request, validator, cancellationToken);

    [HttpDelete("teacher-availability/{availabilityUuid:guid}")]
    public async Task<IActionResult> ArchiveAvailability(
        Guid schoolUuid, Guid availabilityUuid, CancellationToken cancellationToken = default)
    {
        await schedulingInputsService.ArchiveAvailabilityAsync(
            RequireAuthenticatedUser(), schoolUuid, availabilityUuid, cancellationToken);
        return EmptyOkResponse("Teacher availability archived.");
    }

    [HttpGet("academic-terms/{academicTermUuid:guid}/teaching-assignments")]
    [ProducesResponseType<ApiResponse<IReadOnlyList<TeachingAssignmentResponse>>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> ListAssignments(
        Guid schoolUuid, Guid academicTermUuid, CancellationToken cancellationToken = default)
    {
        var result = await schedulingInputsService.ListAssignmentsAsync(
            RequireAuthenticatedUser(), schoolUuid, academicTermUuid, cancellationToken);
        return OkResponse(result);
    }

    [HttpPost("academic-terms/{academicTermUuid:guid}/teaching-assignments")]
    public Task<IActionResult> CreateAssignment(
        Guid schoolUuid, Guid academicTermUuid, [FromBody] SaveTeachingAssignmentRequest request,
        [FromServices] IValidator<SaveTeachingAssignmentRequest> validator,
        CancellationToken cancellationToken = default) =>
        SaveAssignment(schoolUuid, academicTermUuid, null, request, validator, cancellationToken);

    [HttpPut("academic-terms/{academicTermUuid:guid}/teaching-assignments/{assignmentUuid:guid}")]
    public Task<IActionResult> UpdateAssignment(
        Guid schoolUuid, Guid academicTermUuid, Guid assignmentUuid,
        [FromBody] SaveTeachingAssignmentRequest request,
        [FromServices] IValidator<SaveTeachingAssignmentRequest> validator,
        CancellationToken cancellationToken = default) =>
        SaveAssignment(schoolUuid, academicTermUuid, assignmentUuid, request, validator, cancellationToken);

    [HttpDelete("teaching-assignments/{assignmentUuid:guid}")]
    public async Task<IActionResult> ArchiveAssignment(
        Guid schoolUuid, Guid assignmentUuid, CancellationToken cancellationToken = default)
    {
        await schedulingInputsService.ArchiveAssignmentAsync(
            RequireAuthenticatedUser(), schoolUuid, assignmentUuid, cancellationToken);
        return EmptyOkResponse("Teaching assignment archived.");
    }

    [HttpGet("teacher-load-policy")]
    [ProducesResponseType<ApiResponse<TeacherLoadPolicyResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTeacherLoadPolicy(
        Guid schoolUuid, CancellationToken cancellationToken = default)
    {
        var result = await schedulingInputsService.GetTeacherLoadPolicyAsync(
            RequireAuthenticatedUser(), schoolUuid, cancellationToken);
        return OkResponse(result);
    }

    [HttpPut("teachers/{teacherUuid:guid}/load-limits")]
    [ProducesResponseType<ApiResponse<TeacherLoadLimitsResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> SaveTeacherLoadLimits(
        Guid schoolUuid, Guid teacherUuid, [FromBody] SaveTeacherLoadLimitsRequest request,
        [FromServices] IValidator<SaveTeacherLoadLimitsRequest> validator,
        CancellationToken cancellationToken = default)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        var result = await schedulingInputsService.SaveTeacherLoadLimitsAsync(
            RequireAuthenticatedUser(), schoolUuid, teacherUuid, request, cancellationToken);
        return OkResponse(result);
    }

    private async Task<IActionResult> SaveShift(
        Guid schoolUuid,
        Guid academicTermUuid,
        Guid? shiftUuid,
        SaveScheduleShiftRequest request,
        IValidator<SaveScheduleShiftRequest> validator,
        CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        var uuid = await schedulingInputsService.SaveShiftAsync(
            RequireAuthenticatedUser(), schoolUuid, academicTermUuid, shiftUuid, request, cancellationToken);
        return OkResponse(new SchedulingInputMutationResponse(uuid));
    }

    private async Task<IActionResult> SaveAvailability(
        Guid schoolUuid, Guid academicTermUuid, Guid? availabilityUuid,
        SaveTeacherAvailabilityRequest request, IValidator<SaveTeacherAvailabilityRequest> validator,
        CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        var uuid = await schedulingInputsService.SaveAvailabilityAsync(
            RequireAuthenticatedUser(), schoolUuid, academicTermUuid, availabilityUuid, request, cancellationToken);
        return OkResponse(new SchedulingInputMutationResponse(uuid));
    }

    private async Task<IActionResult> SaveAssignment(
        Guid schoolUuid, Guid academicTermUuid, Guid? assignmentUuid,
        SaveTeachingAssignmentRequest request, IValidator<SaveTeachingAssignmentRequest> validator,
        CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        var uuid = await schedulingInputsService.SaveAssignmentAsync(
            RequireAuthenticatedUser(), schoolUuid, academicTermUuid, assignmentUuid, request, cancellationToken);
        return OkResponse(new SchedulingInputMutationResponse(uuid));
    }

    private async Task<IActionResult> SaveTimeSlot(
        Guid schoolUuid,
        Guid shiftUuid,
        Guid? timeSlotUuid,
        SaveScheduleTimeSlotRequest request,
        IValidator<SaveScheduleTimeSlotRequest> validator,
        CancellationToken cancellationToken)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        var uuid = await schedulingInputsService.SaveTimeSlotAsync(
            RequireAuthenticatedUser(), schoolUuid, shiftUuid, timeSlotUuid, request, cancellationToken);
        return OkResponse(new SchedulingInputMutationResponse(uuid));
    }
}
