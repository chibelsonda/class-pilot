using System.Net.Http.Json;
using System.Text.Json;

namespace ClassPilot.Api.Tests.Integration;

[Collection("Scheduling integration")]
public sealed class SchedulingJobsApiFlowTests
{
    [RequiresSchoolsTenantFixtureFact]
    public async Task Enabled_worker_processes_a_queued_job_into_a_staged_result()
    {
        var fixture = TenantFixture.Load();
        const string academicTermUuid = "10000000-0000-4000-8000-000000000012";
        await using var factory = new ApiFactory(enableSchedulingWorker: true);
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantBUserId.ToString());
        var jobsPath = $"/api/v1/schools/{fixture.TenantBSchoolUuid}/academic-terms/{academicTermUuid}/generation-jobs";

        using var enqueueResponse = await client.PostAsJsonAsync(jobsPath, new
        {
            idempotency_key = Guid.NewGuid(),
            seed = 2026,
            time_limit_ms = 15_000,
            baseline_schedule_version_uuid = (Guid?)null,
            regeneration_scope = "full",
            use_advanced_solver = false,
            scope_resource_uuid = (Guid?)null
        });
        var enqueueBody = await enqueueResponse.Content.ReadAsStringAsync();
        Assert.True(enqueueResponse.IsSuccessStatusCode, enqueueBody);
        using var enqueueDocument = JsonDocument.Parse(enqueueBody);
        var jobUuid = enqueueDocument.RootElement.GetProperty("data").GetProperty("job_uuid").GetGuid();

        JsonElement job = default;
        for (var attempt = 0; attempt < 100; attempt++)
        {
            using var listResponse = await client.GetAsync(jobsPath);
            using var listDocument = await ParseAsync(listResponse);
            job = Assert.Single(listDocument.RootElement.GetProperty("data").EnumerateArray(),
                item => item.GetProperty("job_uuid").GetGuid() == jobUuid).Clone();
            if (job.GetProperty("status").GetString() is not ("queued" or "leased")) break;
            await Task.Delay(100);
        }

        Assert.Equal("result_ready", job.GetProperty("status").GetString());
        var expectedMeetingCount = job.GetProperty("expected_meeting_count").GetInt32();
        Assert.True(expectedMeetingCount > 0);
        using var previewResponse = await client.GetAsync(
            $"/api/v1/schools/{fixture.TenantBSchoolUuid}/generation-jobs/{jobUuid}/preview?page=1&page_size=100");
        Assert.Equal(HttpStatusCode.OK, previewResponse.StatusCode);
        using var previewDocument = await ParseAsync(previewResponse);
        var preview = previewDocument.RootElement.GetProperty("data").EnumerateArray();
        Assert.All(preview, entry => Assert.Equal(expectedMeetingCount, entry.GetProperty("total_count").GetInt64()));
        Assert.NotEmpty(preview);

        using var cancelResponse = await client.DeleteAsync(
            $"/api/v1/schools/{fixture.TenantBSchoolUuid}/generation-jobs/{jobUuid}");
        Assert.Equal(HttpStatusCode.OK, cancelResponse.StatusCode);
    }

    [RequiresSchoolsTenantFixtureFact]
    public async Task A_ready_term_can_enqueue_and_cancel_a_generation_job()
    {
        var fixture = TenantFixture.Load();
        const string academicTermUuid = "10000000-0000-4000-8000-000000000012";
        await using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-User-Id", fixture.TenantBUserId.ToString());
        var idempotencyKey = Guid.NewGuid();
        var jobsPath = $"/api/v1/schools/{fixture.TenantBSchoolUuid}/academic-terms/{academicTermUuid}/generation-jobs";

        using var enqueueResponse = await client.PostAsJsonAsync(
            jobsPath,
            new
            {
                idempotency_key = idempotencyKey,
                seed = 2026,
                time_limit_ms = 15_000,
                baseline_schedule_version_uuid = (Guid?)null,
                regeneration_scope = "full",
                use_advanced_solver = false,
                scope_resource_uuid = (Guid?)null
            });
        var enqueueBody = await enqueueResponse.Content.ReadAsStringAsync();
        Assert.True(enqueueResponse.IsSuccessStatusCode, enqueueBody);
        using var enqueueDocument = JsonDocument.Parse(enqueueBody);
        var enqueueData = enqueueDocument.RootElement.GetProperty("data");
        var jobUuid = enqueueData.GetProperty("job_uuid").GetGuid();
        Assert.NotEqual(Guid.Empty, jobUuid);
        Assert.Equal("queued", enqueueData.GetProperty("status").GetString());

        using var listResponse = await client.GetAsync(jobsPath);
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        using var listDocument = await ParseAsync(listResponse);
        var listedJob = Assert.Single(listDocument.RootElement.GetProperty("data").EnumerateArray(),
            item => item.GetProperty("job_uuid").GetGuid() == jobUuid);
        Assert.False(listedJob.TryGetProperty("id", out _));

        using var cancelResponse = await client.DeleteAsync(
            $"/api/v1/schools/{fixture.TenantBSchoolUuid}/generation-jobs/{jobUuid}");
        var cancelBody = await cancelResponse.Content.ReadAsStringAsync();
        Assert.True(cancelResponse.IsSuccessStatusCode, cancelBody);
        using var cancelDocument = JsonDocument.Parse(cancelBody);
        var cancelData = cancelDocument.RootElement.GetProperty("data");
        Assert.Equal(jobUuid, cancelData.GetProperty("job_uuid").GetGuid());
        Assert.Equal("cancelled", cancelData.GetProperty("status").GetString());

        using var duplicateResponse = await client.PostAsJsonAsync(
            jobsPath,
            new
            {
                idempotency_key = idempotencyKey,
                seed = 2026,
                time_limit_ms = 15_000,
                baseline_schedule_version_uuid = (Guid?)null,
                regeneration_scope = "full",
                use_advanced_solver = false,
                scope_resource_uuid = (Guid?)null
            });
        Assert.Equal(HttpStatusCode.OK, duplicateResponse.StatusCode);
        using var duplicateDocument = await ParseAsync(duplicateResponse);
        Assert.Equal(jobUuid, duplicateDocument.RootElement.GetProperty("data").GetProperty("job_uuid").GetGuid());
    }

    private static async Task<JsonDocument> ParseAsync(HttpResponseMessage response)
    {
        await using var content = await response.Content.ReadAsStreamAsync();
        return await JsonDocument.ParseAsync(content);
    }
}
