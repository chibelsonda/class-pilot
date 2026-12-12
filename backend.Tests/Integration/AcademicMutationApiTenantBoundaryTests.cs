using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace ClassPilot.Api.Tests.Integration;

public sealed class AcademicMutationApiTenantBoundaryTests
{
    [RequiresSchoolsTenantFixtureFact]
    public async Task Resource_and_teacher_mutations_stay_inside_the_authenticated_school()
    {
        var fixture = TenantFixture.Load();
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantAUserId.ToString());

        var suffix = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        using var departmentResponse = await client.PostAsJsonAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/departments",
            new { name = $"Backend Test Department {suffix}", code = $"BT-{suffix}" });

        Assert.Equal(HttpStatusCode.OK, departmentResponse.StatusCode);
        using var departmentDocument = await ParseAsync(departmentResponse);
        var departmentData = departmentDocument.RootElement.GetProperty("data");
        Assert.Equal(fixture.TenantASchoolUuid, departmentData.GetProperty("school_uuid").GetGuid());
        var departmentUuid = departmentData.GetProperty("uuid").GetGuid();

        using var teacherResponse = await client.PostAsJsonAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/teachers",
            new
            {
                department_uuid = departmentUuid,
                employee_number = $"BT-{suffix}",
                first_name = "Backend",
                middle_name = (string?)null,
                last_name = "Teacher",
                email = $"backend-{suffix.ToLowerInvariant()}@example.test"
            });

        Assert.Equal(HttpStatusCode.OK, teacherResponse.StatusCode);
        using var teacherDocument = await ParseAsync(teacherResponse);
        var teacherData = teacherDocument.RootElement.GetProperty("data");
        Assert.Equal(fixture.TenantASchoolUuid, teacherData.GetProperty("school_uuid").GetGuid());
        var teacherUuid = teacherData.GetProperty("uuid").GetGuid();

        using var optionsResponse = await client.GetAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/teachers/{teacherUuid}/specializations");
        Assert.Equal(HttpStatusCode.OK, optionsResponse.StatusCode);
        using var optionsDocument = await ParseAsync(optionsResponse);
        var options = optionsDocument.RootElement.GetProperty("data").EnumerateArray().ToArray();
        Assert.NotEmpty(options);
        var subjectUuid = options[0].GetProperty("subject_uuid").GetGuid();

        using var specializationsResponse = await client.PutAsJsonAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/teachers/{teacherUuid}/specializations",
            new { subject_uuids = new[] { subjectUuid } });
        Assert.Equal(HttpStatusCode.OK, specializationsResponse.StatusCode);

        using var updateResponse = await client.PutAsJsonAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/teachers/{teacherUuid}",
            new
            {
                department_uuid = departmentUuid,
                employee_number = $"BT-{suffix}",
                first_name = "Updated",
                middle_name = (string?)null,
                last_name = "Teacher",
                email = $"updated-{suffix.ToLowerInvariant()}@example.test"
            });
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);

        using var archiveResponse = await client.DeleteAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/teachers/{teacherUuid}");
        Assert.Equal(HttpStatusCode.OK, archiveResponse.StatusCode);
    }

    [RequiresSchoolsTenantFixtureFact]
    public async Task A_user_cannot_mutate_another_school()
    {
        var fixture = TenantFixture.Load();
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantBUserId.ToString());

        using var response = await client.PostAsJsonAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/departments",
            new { name = "Cross Tenant Attempt", code = "CROSS-TENANT" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [RequiresSchoolsTenantFixtureFact]
    public async Task Academic_period_routes_enforce_the_authenticated_school_boundary()
    {
        var fixture = TenantFixture.Load();
        await using var factory = new ApiFactory();

        using var authorizedClient = factory.CreateClient();
        authorizedClient.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantAUserId.ToString());
        using var listResponse = await authorizedClient.GetAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/school-years");

        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);

        using var crossTenantClient = factory.CreateClient();
        crossTenantClient.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantBUserId.ToString());
        using var response = await crossTenantClient.PostAsJsonAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/school-years",
            new
            {
                name = "Cross Tenant School Year",
                starts_on = "2026-06-08",
                ends_on = "2027-04-08",
                is_active = false
            });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [RequiresSchoolsTenantFixtureFact]
    public async Task Scheduling_readiness_routes_enforce_the_authenticated_school_boundary()
    {
        var fixture = TenantFixture.Load();
        const string academicTermUuid = "10000000-0000-4000-8000-000000000003";
        await using var factory = new ApiFactory();

        using var authorizedClient = factory.CreateClient();
        authorizedClient.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantAUserId.ToString());
        using var listResponse = await authorizedClient.GetAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/academic-terms/{academicTermUuid}/scheduling-readiness");

        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        using var document = await ParseAsync(listResponse);
        Assert.True(document.RootElement.GetProperty("success").GetBoolean());
        Assert.Equal(JsonValueKind.Array, document.RootElement.GetProperty("data").ValueKind);

        using var crossTenantClient = factory.CreateClient();
        crossTenantClient.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantBUserId.ToString());
        using var response = await crossTenantClient.GetAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/academic-terms/{academicTermUuid}/scheduling-readiness");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [RequiresSchoolsTenantFixtureFact]
    public async Task Scheduling_shift_and_time_slot_routes_stay_inside_the_authenticated_school()
    {
        var fixture = TenantFixture.Load();
        const string academicTermUuid = "10000000-0000-4000-8000-000000000003";
        const string sectionUuid = "40000000-0000-4000-8000-000000000001";
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantAUserId.ToString());

        var suffix = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        using var shiftResponse = await client.PostAsJsonAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/academic-terms/{academicTermUuid}/schedule-shifts",
            new
            {
                name = $"Backend Shift {suffix}",
                code = $"BTS-{suffix}",
                starts_at_minute = 420,
                ends_at_minute = 900,
                section_uuids = new[] { sectionUuid }
            });

        Assert.Equal(HttpStatusCode.OK, shiftResponse.StatusCode);
        using var shiftDocument = await ParseAsync(shiftResponse);
        var shiftUuid = shiftDocument.RootElement.GetProperty("data").GetProperty("uuid").GetGuid();

        using var timeSlotResponse = await client.PostAsJsonAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/schedule-shifts/{shiftUuid}/time-slots",
            new
            {
                day_of_week = 1,
                sequence = 1,
                label = "Backend Period 1",
                starts_at_minute = 420,
                ends_at_minute = 465,
                slot_type = "instructional"
            });

        Assert.Equal(HttpStatusCode.OK, timeSlotResponse.StatusCode);
        using var timeSlotDocument = await ParseAsync(timeSlotResponse);
        var timeSlotUuid = timeSlotDocument.RootElement.GetProperty("data").GetProperty("uuid").GetGuid();

        using var listResponse = await client.GetAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/schedule-shifts/{shiftUuid}/time-slots");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        using var listDocument = await ParseAsync(listResponse);
        Assert.Contains(
            listDocument.RootElement.GetProperty("data").EnumerateArray(),
            item => item.GetProperty("uuid").GetGuid() == timeSlotUuid);

        using var archiveTimeSlotResponse = await client.DeleteAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/schedule-time-slots/{timeSlotUuid}");
        Assert.Equal(HttpStatusCode.OK, archiveTimeSlotResponse.StatusCode);

        using var archiveShiftResponse = await client.DeleteAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/schedule-shifts/{shiftUuid}");
        Assert.Equal(HttpStatusCode.OK, archiveShiftResponse.StatusCode);

        using var crossTenantClient = factory.CreateClient();
        crossTenantClient.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantBUserId.ToString());
        using var crossTenantResponse = await crossTenantClient.GetAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/schedule-shifts/{shiftUuid}/time-slots");
        Assert.Equal(HttpStatusCode.Forbidden, crossTenantResponse.StatusCode);
    }

    [RequiresSchoolsTenantFixtureFact]
    public async Task Remaining_scheduling_input_reads_and_load_mutations_stay_inside_the_authenticated_school()
    {
        var fixture = TenantFixture.Load();
        const string academicTermUuid = "10000000-0000-4000-8000-000000000003";
        const string teacherUuid = "30000000-0000-4000-8000-000000000001";
        await using var factory = new ApiFactory();

        using var authorizedClient = factory.CreateClient();
        authorizedClient.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantAUserId.ToString());

        using var availabilityResponse = await authorizedClient.GetAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/academic-terms/{academicTermUuid}/teacher-availability");
        Assert.Equal(HttpStatusCode.OK, availabilityResponse.StatusCode);

        using var assignmentsResponse = await authorizedClient.GetAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/academic-terms/{academicTermUuid}/teaching-assignments");
        Assert.Equal(HttpStatusCode.OK, assignmentsResponse.StatusCode);

        using var policyResponse = await authorizedClient.GetAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/teacher-load-policy");
        Assert.Equal(HttpStatusCode.OK, policyResponse.StatusCode);

        using var loadResponse = await authorizedClient.PutAsJsonAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/teachers/{teacherUuid}/load-limits",
            new
            {
                max_daily_minutes = 300,
                max_weekly_minutes = 1500,
                overload_authorization_reference = ""
            });
        Assert.Equal(HttpStatusCode.OK, loadResponse.StatusCode);

        using var crossTenantClient = factory.CreateClient();
        crossTenantClient.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantBUserId.ToString());
        using var crossTenantResponse = await crossTenantClient.GetAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/academic-terms/{academicTermUuid}/teaching-assignments");
        Assert.Equal(HttpStatusCode.Forbidden, crossTenantResponse.StatusCode);
    }

    [RequiresSchoolsTenantFixtureFact]
    public async Task Teaching_assignment_route_rejects_duplicate_subject_target_pairs()
    {
        var fixture = TenantFixture.Load();
        const string academicTermUuid = "10000000-0000-4000-8000-000000000003";
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantAUserId.ToString());

        using var response = await client.PostAsJsonAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/academic-terms/{academicTermUuid}/teaching-assignments",
            new
            {
                teacher_uuid = "30000000-0000-4000-8000-000000000001",
                subject_uuid = "20000000-0000-4000-8000-000000000002",
                target_type = "section",
                target_uuid = "40000000-0000-4000-8000-000000000001",
                meetings_per_week = 1,
                meeting_duration_minutes = 45,
                required_instructional_minutes = 45,
                consecutive_periods = 1,
                required_room_type = "classroom",
                preferred_room_uuid = (Guid?)null,
                is_locked = false
            });

        var body = await response.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains("already assigned", body, StringComparison.OrdinalIgnoreCase);
    }

    [RequiresSchoolsTenantFixtureFact]
    public async Task Scheduling_policy_routes_stay_inside_the_authenticated_school()
    {
        var fixture = TenantFixture.Load();
        const string academicTermUuid = "10000000-0000-4000-8000-000000000003";
        await using var factory = new ApiFactory();
        using var authorizedClient = factory.CreateClient();
        authorizedClient.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantAUserId.ToString());

        var suffix = Guid.NewGuid().ToString("N")[..8];
        var policy = new
        {
            name = $"Backend Policy {suffix}",
            optimization_preset = "balanced",
            max_consecutive_periods = 3,
            minimize_teacher_gaps_weight = 70,
            minimize_section_gaps_weight = 70,
            distribute_subjects_weight = 80,
            minimize_room_transfers_weight = 40,
            preferred_periods_weight = 60,
            reduce_consecutive_weight = 60,
            designated_rooms_weight = 50,
            balance_early_late_weight = 35,
            preserve_existing_weight = 90
        };

        using var createResponse = await authorizedClient.PostAsJsonAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/scheduling-policies", policy);
        Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);
        using var createDocument = await ParseAsync(createResponse);
        var policyData = createDocument.RootElement.GetProperty("data");
        Assert.False(policyData.TryGetProperty("id", out _));
        var policyUuid = policyData.GetProperty("uuid").GetGuid();

        using var listResponse = await authorizedClient.GetAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/academic-terms/{academicTermUuid}/scheduling-policies");
        var listBody = await listResponse.Content.ReadAsStringAsync();
        Assert.True(listResponse.StatusCode == HttpStatusCode.OK, listBody);
        using var listDocument = await ParseAsync(listResponse);
        Assert.Contains(
            listDocument.RootElement.GetProperty("data").EnumerateArray(),
            item => item.GetProperty("uuid").GetGuid() == policyUuid);

        using var assignResponse = await authorizedClient.PutAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/academic-terms/{academicTermUuid}/scheduling-policies/{policyUuid}",
            content: null);
        Assert.Equal(HttpStatusCode.OK, assignResponse.StatusCode);

        using var crossTenantClient = factory.CreateClient();
        crossTenantClient.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantBUserId.ToString());
        using var crossTenantResponse = await crossTenantClient.GetAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/academic-terms/{academicTermUuid}/scheduling-policies");
        Assert.Equal(HttpStatusCode.Forbidden, crossTenantResponse.StatusCode);
    }

    [RequiresSchoolsTenantFixtureFact]
    public async Task Generation_job_routes_stay_inside_the_authenticated_school()
    {
        var fixture = TenantFixture.Load();
        const string academicTermUuid = "10000000-0000-4000-8000-000000000003";
        await using var factory = new ApiFactory();

        using var authorizedClient = factory.CreateClient();
        authorizedClient.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantAUserId.ToString());
        using var listResponse = await authorizedClient.GetAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/academic-terms/{academicTermUuid}/generation-jobs");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        using var listDocument = await ParseAsync(listResponse);
        Assert.Equal(JsonValueKind.Array, listDocument.RootElement.GetProperty("data").ValueKind);

        using var crossTenantClient = factory.CreateClient();
        crossTenantClient.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantBUserId.ToString());
        using var crossTenantResponse = await crossTenantClient.GetAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/academic-terms/{academicTermUuid}/generation-jobs");
        Assert.Equal(HttpStatusCode.Forbidden, crossTenantResponse.StatusCode);
    }

    [RequiresSchoolsTenantFixtureFact]
    public async Task Schedule_version_routes_stay_inside_the_authenticated_school()
    {
        var fixture = TenantFixture.Load();
        const string academicTermUuid = "10000000-0000-4000-8000-000000000003";
        await using var factory = new ApiFactory();

        using var authorizedClient = factory.CreateClient();
        authorizedClient.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantAUserId.ToString());
        using var listResponse = await authorizedClient.GetAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/academic-terms/{academicTermUuid}/schedule-versions");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        using var listDocument = await ParseAsync(listResponse);
        Assert.Equal(JsonValueKind.Array, listDocument.RootElement.GetProperty("data").ValueKind);

        using var crossTenantClient = factory.CreateClient();
        crossTenantClient.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantBUserId.ToString());
        using var crossTenantResponse = await crossTenantClient.GetAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/academic-terms/{academicTermUuid}/schedule-versions");
        Assert.Equal(HttpStatusCode.Forbidden, crossTenantResponse.StatusCode);
    }

    [RequiresSchoolsTenantFixtureFact]
    public async Task Subscription_and_billing_routes_stay_inside_the_authenticated_school()
    {
        var fixture = TenantFixture.Load();
        await using var factory = new ApiFactory();

        using var authorizedClient = factory.CreateClient();
        authorizedClient.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantAUserId.ToString());
        using var plansResponse = await authorizedClient.GetAsync("/api/v1/subscriptions/plans");
        Assert.Equal(HttpStatusCode.OK, plansResponse.StatusCode);
        using var plansDocument = await ParseAsync(plansResponse);
        Assert.Equal(JsonValueKind.Array, plansDocument.RootElement.GetProperty("data").ValueKind);

        using var requestsResponse = await authorizedClient.GetAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/billing-requests");
        Assert.Equal(HttpStatusCode.OK, requestsResponse.StatusCode);
        using var requestsDocument = await ParseAsync(requestsResponse);
        Assert.Equal(JsonValueKind.Array, requestsDocument.RootElement.GetProperty("data").ValueKind);

        using var crossTenantClient = factory.CreateClient();
        crossTenantClient.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantBUserId.ToString());
        using var crossTenantResponse = await crossTenantClient.GetAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/billing-requests");
        Assert.Equal(HttpStatusCode.Forbidden, crossTenantResponse.StatusCode);
    }

    [RequiresSchoolsTenantFixtureFact]
    public async Task Platform_routes_require_platform_administrator_access()
    {
        var fixture = TenantFixture.Load();
        await using var factory = new ApiFactory();

        using var platformClient = factory.CreateClient();
        platformClient.DefaultRequestHeaders.Add(
            "X-Test-User-Id", "90000000-0000-4000-8000-000000000003");
        using var contextResponse = await platformClient.GetAsync("/api/v1/platform/context");
        Assert.Equal(HttpStatusCode.OK, contextResponse.StatusCode);
        using var contextDocument = await ParseAsync(contextResponse);
        Assert.True(contextDocument.RootElement.GetProperty("data").GetProperty("is_platform_administrator").GetBoolean());

        using var overviewResponse = await platformClient.GetAsync("/api/v1/platform/overview");
        Assert.Equal(HttpStatusCode.OK, overviewResponse.StatusCode);

        using var schoolsResponse = await platformClient.GetAsync(
            "/api/v1/platform/schools?page=1&page_size=100");
        Assert.Equal(HttpStatusCode.OK, schoolsResponse.StatusCode);
        using var schoolsDocument = await ParseAsync(schoolsResponse);
        Assert.Equal(JsonValueKind.Array, schoolsDocument.RootElement.GetProperty("data").ValueKind);

        foreach (var route in new[]
        {
            "/api/v1/platform/subscription-plans",
            "/api/v1/platform/billing-requests?status=pending&limit=200",
            "/api/v1/platform/audit-logs?action=&page=1&page_size=100",
            "/api/v1/platform/curriculum-reviews?status=pending_review&limit=200"
        })
        {
            using var response = await platformClient.GetAsync(route);
            var body = await response.Content.ReadAsStringAsync();
            Assert.True(response.IsSuccessStatusCode, $"{route}: {response.StatusCode}: {body}");
        }

        using var schoolClient = factory.CreateClient();
        schoolClient.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantAUserId.ToString());
        using var forbiddenResponse = await schoolClient.GetAsync("/api/v1/platform/overview");
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenResponse.StatusCode);
    }

    [RequiresSchoolsTenantFixtureFact]
    public async Task Member_and_invitation_routes_stay_inside_the_authenticated_school()
    {
        var fixture = TenantFixture.Load();
        await using var factory = new ApiFactory();

        using var authorizedClient = factory.CreateClient();
        authorizedClient.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantAUserId.ToString());
        using var membersResponse = await authorizedClient.GetAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/members");
        Assert.Equal(HttpStatusCode.OK, membersResponse.StatusCode);
        using var membersDocument = await ParseAsync(membersResponse);
        Assert.Equal(JsonValueKind.Array, membersDocument.RootElement.GetProperty("data").ValueKind);

        using var invitationsResponse = await authorizedClient.GetAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/invitations");
        Assert.Equal(HttpStatusCode.OK, invitationsResponse.StatusCode);

        using var createResponse = await authorizedClient.PostAsJsonAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/invitations",
            new { email = "backend-member@example.test", role_code = "viewer", expires_in_days = 7 });
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        using var createDocument = await ParseAsync(createResponse);
        var invitationUuid = createDocument.RootElement.GetProperty("data")
            .GetProperty("invitation_uuid").GetGuid();
        Assert.Equal(48, createDocument.RootElement.GetProperty("data")
            .GetProperty("claim_code").GetString()!.Length);

        using var revokeResponse = await authorizedClient.DeleteAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/invitations/{invitationUuid}");
        Assert.Equal(HttpStatusCode.OK, revokeResponse.StatusCode);

        using var crossTenantClient = factory.CreateClient();
        crossTenantClient.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantBUserId.ToString());
        using var crossTenantResponse = await crossTenantClient.GetAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/members");
        Assert.Equal(HttpStatusCode.Forbidden, crossTenantResponse.StatusCode);
    }

    [RequiresSchoolsTenantFixtureFact]
    public async Task Academic_configuration_routes_stay_inside_the_authenticated_school()
    {
        var fixture = TenantFixture.Load();
        await using var factory = new ApiFactory();

        using var authorizedClient = factory.CreateClient();
        authorizedClient.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantAUserId.ToString());
        using var gradeLevelsResponse = await authorizedClient.GetAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/grade-levels");
        Assert.Equal(HttpStatusCode.OK, gradeLevelsResponse.StatusCode);
        using var gradeLevelsDocument = await ParseAsync(gradeLevelsResponse);
        Assert.Equal(JsonValueKind.Array, gradeLevelsDocument.RootElement.GetProperty("data").ValueKind);

        using var curriculaResponse = await authorizedClient.GetAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/curricula");
        Assert.Equal(HttpStatusCode.OK, curriculaResponse.StatusCode);
        using var curriculaDocument = await ParseAsync(curriculaResponse);
        Assert.Equal(JsonValueKind.Array, curriculaDocument.RootElement.GetProperty("data").ValueKind);

        using var crossTenantClient = factory.CreateClient();
        crossTenantClient.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantBUserId.ToString());
        using var crossTenantResponse = await crossTenantClient.GetAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/grade-levels");
        Assert.Equal(HttpStatusCode.Forbidden, crossTenantResponse.StatusCode);
    }

    [RequiresSchoolsTenantFixtureFact]
    public async Task Sections_and_imports_use_the_school_grade_catalog()
    {
        var fixture = TenantFixture.Load();
        const string schoolYearUuid = "10000000-0000-4000-8000-000000000002";
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantAUserId.ToString());
        using var otherClient = factory.CreateClient();
        otherClient.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantBUserId.ToString());

        var schoolPath = $"/api/v1/schools/{fixture.TenantASchoolUuid}";
        var gradePath = $"{schoolPath}/grade-levels";
        using var gradesResponse = await client.GetAsync(gradePath);
        Assert.Equal(HttpStatusCode.OK, gradesResponse.StatusCode);
        using var grades = await ParseAsync(gradesResponse);
        var grade = Assert.Single(grades.RootElement.GetProperty("data").EnumerateArray(),
            item => item.GetProperty("grade_number").GetInt32() == 12);
        var gradeUuid = grade.GetProperty("uuid").GetGuid();
        var label = grade.GetProperty("label").GetString();
        using var otherGradesResponse = await otherClient.GetAsync($"/api/v1/schools/{fixture.TenantBSchoolUuid}/grade-levels");
        using var otherGrades = await ParseAsync(otherGradesResponse);
        var otherGradeUuid = Assert.Single(otherGrades.RootElement.GetProperty("data").EnumerateArray(),
            item => item.GetProperty("grade_number").GetInt32() == 12).GetProperty("uuid").GetGuid();

        var suffix = Guid.NewGuid().ToString("N")[..8];
        var sectionRequest = new
        {
            school_year_uuid = schoolYearUuid, code = $"12-{suffix}", name = $"Test Section {suffix}",
            grade_level_uuid = gradeUuid, student_count = 20
        };
        using var wrongSchool = await client.PostAsJsonAsync($"{schoolPath}/sections",
            sectionRequest with { grade_level_uuid = otherGradeUuid });
        Assert.Equal(HttpStatusCode.BadRequest, wrongSchool.StatusCode);

        using var created = await client.PostAsJsonAsync($"{schoolPath}/sections", sectionRequest);
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        using var createdJson = await ParseAsync(created);
        var section = createdJson.RootElement.GetProperty("data");
        var sectionUuid = section.GetProperty("uuid").GetGuid();
        Assert.Equal(gradeUuid, section.GetProperty("grade_level_uuid").GetGuid());
        Assert.Equal(12, section.GetProperty("grade_level").GetInt32());
        Assert.False(section.TryGetProperty("grade_level_id", out _));

        using var renumbered = await client.PutAsJsonAsync(gradePath,
            new { grade_level_uuid = gradeUuid, grade_number = 11, label, stage = "senior_high" });
        Assert.Equal(HttpStatusCode.BadRequest, renumbered.StatusCode);

        using var archived = await client.DeleteAsync($"{gradePath}/{gradeUuid}");
        Assert.Equal(HttpStatusCode.OK, archived.StatusCode);
        try
        {
            using var blocked = await client.PostAsJsonAsync($"{schoolPath}/sections",
                sectionRequest with { code = $"ARCH-{suffix}", name = $"Archived Grade Section {suffix}" });
            Assert.Equal(HttpStatusCode.BadRequest, blocked.StatusCode);

            using var historical = await client.PutAsJsonAsync($"{schoolPath}/sections/{sectionUuid}",
                sectionRequest with { student_count = 21 });
            Assert.Equal(HttpStatusCode.OK, historical.StatusCode);
            using var historicalJson = await ParseAsync(historical);
            Assert.Equal(gradeUuid, historicalJson.RootElement.GetProperty("data").GetProperty("grade_level_uuid").GetGuid());

            using var profileResponse = await client.GetAsync($"{schoolPath}/profile");
            using var profile = await ParseAsync(profileResponse);
            Assert.DoesNotContain(12, profile.RootElement.GetProperty("data").GetProperty("supported_grade_levels")
                .EnumerateArray().Select(item => item.GetInt32()));

            var row = new Dictionary<string, string>
            {
                ["code"] = $"CSV-{suffix}", ["name"] = $"Imported Section {suffix}",
                ["grade_level"] = "12", ["student_count"] = "18"
            };
            var importRequest = new
            {
                school_year_uuid = schoolYearUuid, resource_type = "sections", file_name = "grades.csv", rows = new[] { row }
            };
            using var failed = await client.PostAsJsonAsync($"{schoolPath}/imports", importRequest);
            using var failedJson = await ParseAsync(failed);
            var errors = failedJson.RootElement.GetProperty("data").GetProperty("errors");
            Assert.Equal("grade_level", Assert.Single(errors.EnumerateArray()).GetProperty("field_name").GetString());

            row["grade_level"] = "11";
            using var imported = await client.PostAsJsonAsync($"{schoolPath}/imports", importRequest);
            using var importedJson = await ParseAsync(imported);
            Assert.Equal(1, importedJson.RootElement.GetProperty("data").GetProperty("imported_count").GetInt32());
        }
        finally
        {
            using var restored = await client.PutAsJsonAsync(gradePath,
                new { grade_number = 12, label, stage = "senior_high" });
            Assert.Equal(HttpStatusCode.OK, restored.StatusCode);
            using var restoredJson = await ParseAsync(restored);
            Assert.Equal(gradeUuid, restoredJson.RootElement.GetProperty("data").GetProperty("uuid").GetGuid());
        }
    }

    [RequiresSchoolsTenantFixtureFact]
    public async Task Notification_routes_stay_inside_the_authenticated_school()
    {
        var fixture = TenantFixture.Load();
        await using var factory = new ApiFactory();

        using var authorizedClient = factory.CreateClient();
        authorizedClient.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantAUserId.ToString());
        using var centerResponse = await authorizedClient.GetAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/notifications?limit=20&unread_only=false");
        Assert.Equal(HttpStatusCode.OK, centerResponse.StatusCode);
        using var centerDocument = await ParseAsync(centerResponse);
        Assert.Equal(JsonValueKind.Object, centerDocument.RootElement.GetProperty("data").ValueKind);

        using var preferencesResponse = await authorizedClient.GetAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/notification-preferences");
        Assert.Equal(HttpStatusCode.OK, preferencesResponse.StatusCode);

        using var saveResponse = await authorizedClient.PutAsJsonAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/notification-preferences",
            new
            {
                schedule_submitted = true,
                schedule_approved = true,
                schedule_changes_requested = false,
                schedule_published = true,
                email_enabled = false
            });
        Assert.Equal(HttpStatusCode.OK, saveResponse.StatusCode);

        using var readResponse = await authorizedClient.PostAsJsonAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/notifications/read",
            new { notification_uuid = (Guid?)null });
        Assert.Equal(HttpStatusCode.OK, readResponse.StatusCode);

        using var crossTenantClient = factory.CreateClient();
        crossTenantClient.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantBUserId.ToString());
        using var crossTenantResponse = await crossTenantClient.GetAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/notifications");
        Assert.Equal(HttpStatusCode.Forbidden, crossTenantResponse.StatusCode);
    }

    [RequiresSchoolsTenantFixtureFact]
    public async Task School_profile_routes_stay_inside_the_authenticated_school()
    {
        var fixture = TenantFixture.Load();
        await using var factory = new ApiFactory();

        using var authorizedClient = factory.CreateClient();
        authorizedClient.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantAUserId.ToString());
        using var profileResponse = await authorizedClient.GetAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/profile");
        Assert.Equal(HttpStatusCode.OK, profileResponse.StatusCode);
        using var profileDocument = await ParseAsync(profileResponse);
        Assert.Equal(fixture.TenantASchoolUuid,
            profileDocument.RootElement.GetProperty("data").GetProperty("school_uuid").GetGuid());

        using var saveResponse = await authorizedClient.PutAsJsonAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/profile",
            new
            {
                name = "Bayani Demonstration High School",
                school_code = "SYN-001",
                school_type = "public_secondary",
                region = (string?)null,
                schools_division = (string?)null,
                district = (string?)null,
                address = (string?)null,
                school_head_name = (string?)null,
                contact_email = (string?)null,
                contact_phone = (string?)null,
                timezone = "Asia/Manila"
            });
        Assert.Equal(HttpStatusCode.OK, saveResponse.StatusCode);

        using var crossTenantClient = factory.CreateClient();
        crossTenantClient.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantBUserId.ToString());
        using var crossTenantResponse = await crossTenantClient.GetAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/profile");
        Assert.Equal(HttpStatusCode.Forbidden, crossTenantResponse.StatusCode);
    }

    [RequiresSchoolsTenantFixtureFact]
    public async Task Teacher_portal_routes_stay_inside_the_authenticated_school()
    {
        var fixture = TenantFixture.Load();
        const string teacherUuid = "30000000-0000-4000-8000-000000000001";
        await using var factory = new ApiFactory();

        using var authorizedClient = factory.CreateClient();
        authorizedClient.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantAUserId.ToString());
        using var optionsResponse = await authorizedClient.GetAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/teacher-portal/account-links/{teacherUuid}");
        Assert.Equal(HttpStatusCode.OK, optionsResponse.StatusCode);
        using var optionsDocument = await ParseAsync(optionsResponse);
        Assert.Equal(JsonValueKind.Array, optionsDocument.RootElement.GetProperty("data").ValueKind);

        using var contextResponse = await authorizedClient.GetAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/teacher-portal/context");
        Assert.Equal(HttpStatusCode.OK, contextResponse.StatusCode);

        using var crossTenantClient = factory.CreateClient();
        crossTenantClient.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantBUserId.ToString());
        using var crossTenantResponse = await crossTenantClient.GetAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/teacher-portal/context");
        Assert.Equal(HttpStatusCode.Forbidden, crossTenantResponse.StatusCode);
    }

    [RequiresSchoolsTenantFixtureFact]
    public async Task Substitution_routes_stay_inside_the_authenticated_school()
    {
        var fixture = TenantFixture.Load();
        await using var factory = new ApiFactory();

        using var authorizedClient = factory.CreateClient();
        authorizedClient.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantAUserId.ToString());
        using var absencesResponse = await authorizedClient.GetAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/substitutions/absences");
        Assert.Equal(HttpStatusCode.OK, absencesResponse.StatusCode);
        using var absencesDocument = await ParseAsync(absencesResponse);
        Assert.Equal(JsonValueKind.Array, absencesDocument.RootElement.GetProperty("data").ValueKind);

        using var entriesResponse = await authorizedClient.GetAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/substitutions/entries?occurrence_date=2027-01-10");
        Assert.Equal(HttpStatusCode.OK, entriesResponse.StatusCode);

        using var crossTenantClient = factory.CreateClient();
        crossTenantClient.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantBUserId.ToString());
        using var crossTenantResponse = await crossTenantClient.GetAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/substitutions/absences");
        Assert.Equal(HttpStatusCode.Forbidden, crossTenantResponse.StatusCode);
    }

    [RequiresSchoolsTenantFixtureFact]
    public async Task Import_routes_stay_inside_the_authenticated_school()
    {
        var fixture = TenantFixture.Load();
        await using var factory = new ApiFactory();

        using var authorizedClient = factory.CreateClient();
        authorizedClient.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantAUserId.ToString());
        var suffix = Guid.NewGuid().ToString("N")[..8].ToUpperInvariant();
        using var importResponse = await authorizedClient.PostAsJsonAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/imports",
            new
            {
                school_year_uuid = (Guid?)null,
                resource_type = "departments",
                file_name = "backend-test.csv",
                rows = new[] { new { name = $"Imported {suffix}", code = $"IMP-{suffix}" } }
            });
        Assert.Equal(HttpStatusCode.OK, importResponse.StatusCode);
        using var importDocument = await ParseAsync(importResponse);
        Assert.Equal(1, importDocument.RootElement.GetProperty("data").GetProperty("imported_count").GetInt32());

        using var jobsResponse = await authorizedClient.GetAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/imports");
        Assert.Equal(HttpStatusCode.OK, jobsResponse.StatusCode);

        using var crossTenantClient = factory.CreateClient();
        crossTenantClient.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantBUserId.ToString());
        using var crossTenantResponse = await crossTenantClient.GetAsync(
            $"/api/v1/schools/{fixture.TenantASchoolUuid}/imports");
        Assert.Equal(HttpStatusCode.Forbidden, crossTenantResponse.StatusCode);
    }

    private static async Task<JsonDocument> ParseAsync(HttpResponseMessage response)
    {
        await using var content = await response.Content.ReadAsStreamAsync();
        return await JsonDocument.ParseAsync(content);
    }
}
