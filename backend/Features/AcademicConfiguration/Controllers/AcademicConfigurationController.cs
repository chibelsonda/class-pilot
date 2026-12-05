using ClassPilot.Api.Common.Api;
using ClassPilot.Api.Common.Constants;
using ClassPilot.Api.Common.Exceptions;
using ClassPilot.Api.Common.Validation;
using ClassPilot.Api.Features.AcademicConfiguration.Requests;
using ClassPilot.Api.Features.AcademicConfiguration.Responses;
using ClassPilot.Api.Features.AcademicConfiguration.Services;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ClassPilot.Api.Features.AcademicConfiguration.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/schools/{schoolUuid:guid}")]
[EnableRateLimiting(RateLimitPolicies.ApiRead)]
public sealed class AcademicConfigurationController(AcademicConfigurationService configurationService)
    : BaseApiController
{
    [HttpGet("grade-levels")]
    public async Task<IActionResult> ListGradeLevels(
        Guid schoolUuid, CancellationToken cancellationToken = default) =>
        OkResponse(await configurationService.ListGradeLevelsAsync(
            RequireAuthenticatedUser(), schoolUuid, cancellationToken));

    [HttpPut("grade-levels")]
    public async Task<IActionResult> SaveGradeLevel(
        Guid schoolUuid,
        [FromBody] SaveGradeLevelRequest request,
        [FromServices] IValidator<SaveGradeLevelRequest> validator,
        CancellationToken cancellationToken = default)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await configurationService.SaveGradeLevelAsync(
            RequireAuthenticatedUser(), schoolUuid, request, cancellationToken));
    }

    [HttpDelete("grade-levels/{gradeLevelUuid:guid}")]
    public async Task<IActionResult> ArchiveGradeLevel(
        Guid schoolUuid, Guid gradeLevelUuid, CancellationToken cancellationToken = default)
    {
        await configurationService.ArchiveGradeLevelAsync(
            RequireAuthenticatedUser(), schoolUuid, gradeLevelUuid, cancellationToken);
        return EmptyOkResponse("Grade level archived.");
    }

    [HttpGet("curricula")]
    public async Task<IActionResult> ListCurricula(
        Guid schoolUuid, CancellationToken cancellationToken = default) =>
        OkResponse(await configurationService.ListCurriculaAsync(
            RequireAuthenticatedUser(), schoolUuid, cancellationToken));

    [HttpPut("curricula")]
    public async Task<IActionResult> SaveCurriculum(
        Guid schoolUuid,
        [FromBody] SaveCurriculumRequest request,
        [FromServices] IValidator<SaveCurriculumRequest> validator,
        CancellationToken cancellationToken = default)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await configurationService.SaveCurriculumAsync(
            RequireAuthenticatedUser(), schoolUuid, request, cancellationToken));
    }

    [HttpDelete("curricula/{curriculumUuid:guid}")]
    public async Task<IActionResult> ArchiveCurriculum(
        Guid schoolUuid, Guid curriculumUuid, CancellationToken cancellationToken = default)
    {
        await configurationService.ArchiveCurriculumAsync(
            RequireAuthenticatedUser(), schoolUuid, curriculumUuid, cancellationToken);
        return EmptyOkResponse("Curriculum archived.");
    }

    [HttpGet("curriculum-requirements")]
    public async Task<IActionResult> ListCurriculumRequirements(
        Guid schoolUuid,
        [FromQuery(Name = "version_uuid")] Guid versionUuid,
        CancellationToken cancellationToken = default) =>
        OkResponse(await configurationService.ListRequirementsAsync(
            RequireAuthenticatedUser(), schoolUuid, versionUuid, cancellationToken));

    [HttpPut("curriculum-requirements")]
    public async Task<IActionResult> SaveCurriculumRequirement(
        Guid schoolUuid,
        [FromBody] SaveCurriculumRequirementRequest request,
        [FromServices] IValidator<SaveCurriculumRequirementRequest> validator,
        CancellationToken cancellationToken = default)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        return OkResponse(await configurationService.SaveRequirementAsync(
            RequireAuthenticatedUser(), schoolUuid, request, cancellationToken));
    }

    [HttpDelete("curriculum-requirements/{requirementUuid:guid}")]
    public async Task<IActionResult> ArchiveCurriculumRequirement(
        Guid schoolUuid, Guid requirementUuid, CancellationToken cancellationToken = default)
    {
        await configurationService.ArchiveRequirementAsync(
            RequireAuthenticatedUser(), schoolUuid, requirementUuid, cancellationToken);
        return EmptyOkResponse("Curriculum requirement archived.");
    }

    [HttpGet("school-years/{schoolYearUuid:guid}/learning-groups")]
    public async Task<IActionResult> ListLearningGroups(
        Guid schoolUuid,
        Guid schoolYearUuid,
        [FromQuery(Name = "academic_term_uuid")] Guid? academicTermUuid,
        CancellationToken cancellationToken = default) =>
        OkResponse(await configurationService.ListLearningGroupsAsync(
            RequireAuthenticatedUser(), schoolUuid, schoolYearUuid, academicTermUuid, cancellationToken));

    [HttpPut("school-years/{schoolYearUuid:guid}/learning-groups")]
    public async Task<IActionResult> SaveLearningGroup(
        Guid schoolUuid,
        Guid schoolYearUuid,
        [FromBody] SaveLearningGroupRequest request,
        [FromServices] IValidator<SaveLearningGroupRequest> validator,
        CancellationToken cancellationToken = default)
    {
        await validator.ValidateWithCustomExceptionAsync(request, cancellationToken);
        if (request.SchoolYearUuid != schoolYearUuid)
        {
            throw new RequestValidationException(
                "The school year route and request do not match.",
                new Dictionary<string, string[]>
                {
                    ["school_year_uuid"] = ["The school year route and request must match."]
                });
        }

        return OkResponse(await configurationService.SaveLearningGroupAsync(
            RequireAuthenticatedUser(), schoolUuid, request, cancellationToken));
    }

    [HttpDelete("learning-groups/{learningGroupUuid:guid}")]
    public async Task<IActionResult> ArchiveLearningGroup(
        Guid schoolUuid, Guid learningGroupUuid, CancellationToken cancellationToken = default)
    {
        await configurationService.ArchiveLearningGroupAsync(
            RequireAuthenticatedUser(), schoolUuid, learningGroupUuid, cancellationToken);
        return EmptyOkResponse("Learning group archived.");
    }
}
