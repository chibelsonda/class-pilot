using System.Text.Json;
using ClassPilot.Api.Data;
using ClassPilot.Api.Features.SchedulingJobs.Entities;
using Microsoft.EntityFrameworkCore;

namespace ClassPilot.Api.Features.SchedulingJobs.Worker;

public sealed class SchedulingJobWorker(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<SchedulingJobWorker> logger) : BackgroundService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };

    private readonly long workerId = Math.Max(1, Environment.ProcessId);
    private readonly TimeSpan pollInterval = TimeSpan.FromSeconds(
        Math.Clamp(configuration.GetValue("Scheduling:Worker:PollSeconds", 5), 1, 60));
    private readonly int leaseSeconds = Math.Clamp(
        configuration.GetValue("Scheduling:Worker:LeaseSeconds", 120), 30, 300);
    private readonly bool enabled = configuration.GetValue("Scheduling:Worker:Enabled", false);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!enabled)
        {
            logger.LogInformation("Scheduling generation worker is disabled.");
            return;
        }

        logger.LogInformation("Scheduling generation worker started.");
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var job = await LeaseAsync(stoppingToken);
                if (job is null)
                {
                    await Task.Delay(pollInterval, stoppingToken);
                    continue;
                }
                await ProcessAsync(job, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Scheduling generation worker iteration failed.");
                await Task.Delay(pollInterval, stoppingToken);
            }
        }
    }

    private async Task<LeasedGenerationJob?> LeaseAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var now = DateTime.UtcNow;
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE app.schedule_generation_jobs
            SET status = 'cancelled', completed_at = {now}, leased_by_worker_id = NULL,
                lease_token = NULL, leased_until = NULL, updated_at = {now}
            WHERE status = 'leased' AND leased_until < {now} AND cancel_requested_at IS NOT NULL;
            UPDATE app.schedule_generation_jobs
            SET status = 'failed', completed_at = {now}, failure_code = 'lease_attempts_exhausted',
                leased_by_worker_id = NULL, lease_token = NULL, leased_until = NULL, updated_at = {now}
            WHERE status = 'leased' AND leased_until < {now} AND cancel_requested_at IS NULL
                AND attempt_count >= max_attempts;
            """, cancellationToken);

        var job = await db.ScheduleGenerationJobs.FromSqlRaw("""
            SELECT job.*
            FROM app.schedule_generation_jobs AS job
            WHERE (job.status = 'queued' AND job.available_at <= now())
               OR (job.status = 'leased' AND job.leased_until < now()
                   AND job.cancel_requested_at IS NULL AND job.attempt_count < job.max_attempts)
            ORDER BY job.available_at, job.created_at
            FOR UPDATE SKIP LOCKED
            LIMIT 1
            """).SingleOrDefaultAsync(cancellationToken);
        if (job is null)
        {
            await transaction.CommitAsync(cancellationToken);
            return null;
        }

        job.Status = "leased";
        job.LeasedByWorkerId = workerId;
        job.LeaseToken = Guid.NewGuid();
        job.LeasedUntil = now.AddSeconds(leaseSeconds);
        job.HeartbeatAt = now;
        job.AttemptCount++;
        job.StartedAt ??= now;
        job.FailureCode = null;
        job.UpdatedAt = now;
        await db.SaveChangesAsync(cancellationToken);

        var schoolUuid = await db.Schools.Where(item => item.Id == job.SchoolId).Select(item => item.Uuid).SingleAsync(cancellationToken);
        var termUuid = await db.AcademicTerms.Where(item => item.SchoolId == job.SchoolId && item.Id == job.AcademicTermId).Select(item => item.Uuid).SingleAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new(job.Uuid, schoolUuid, termUuid, job.SolverKind, job.ProblemSnapshot, job.LeaseToken!.Value,
            job.AttemptCount, job.UseAdvancedSolver);
    }

    private async Task ProcessAsync(LeasedGenerationJob job, CancellationToken stoppingToken)
    {
        logger.LogInformation("Generation job {JobUuid} leased on attempt {AttemptNumber}.", job.JobUuid, job.AttemptNumber);
        if (job.SolverKind != "ortools_cp_sat")
        {
            await FailAsync(job, "unsupported_solver_kind", retryable: false, stoppingToken);
            return;
        }

        SchedulingProblem problem;
        try
        {
            problem = SchedulingProblem.Parse(job.ProblemSnapshot);
            if (problem.SchoolUuid != job.SchoolUuid || problem.AcademicTermUuid != job.AcademicTermUuid)
                throw new SchedulingContractException("Leased tenant UUIDs do not match the immutable snapshot.");
        }
        catch (SchedulingContractException exception)
        {
            logger.LogWarning(exception, "Generation job {JobUuid} snapshot was rejected.", job.JobUuid);
            await FailAsync(job, "invalid_problem_snapshot", retryable: false, stoppingToken);
            return;
        }

        using var linkedCancellation = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        using var heartbeatCancellation = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        var heartbeatTask = HeartbeatLoopAsync(job, linkedCancellation, heartbeatCancellation.Token);
        SolveResult result;
        try
        {
            result = SchedulingSolver.Solve(problem, linkedCancellation.Token, optimize: job.UseAdvancedSolver);
        }
        catch (SchedulingContractException exception)
        {
            logger.LogWarning(exception, "Generation job {JobUuid} produced an invalid solver result.", job.JobUuid);
            heartbeatCancellation.Cancel();
            await heartbeatTask;
            await FailAsync(job, "invalid_solver_result", retryable: false, stoppingToken);
            return;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Generation job {JobUuid} solver execution failed.", job.JobUuid);
            heartbeatCancellation.Cancel();
            await heartbeatTask;
            await FailAsync(job, "unexpected_solver_failure", retryable: true, stoppingToken);
            return;
        }

        heartbeatCancellation.Cancel();
        await heartbeatTask;
        if (linkedCancellation.IsCancellationRequested && !stoppingToken.IsCancellationRequested)
        {
            if (await IsCancellationRequestedAsync(job, stoppingToken))
            {
                await CompleteAsync(job, result, stoppingToken);
                return;
            }
            await FailAsync(job, "heartbeat_failed", retryable: true, stoppingToken);
            return;
        }

        try
        {
            await CompleteAsync(job, result, stoppingToken);
            logger.LogInformation("Generation job {JobUuid} completed with status {Status}.", job.JobUuid, result.Status);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Generation job {JobUuid} completion failed.", job.JobUuid);
            await FailAsync(job, "completion_request_failed", retryable: true, stoppingToken);
        }
    }

    private async Task HeartbeatLoopAsync(LeasedGenerationJob job, CancellationTokenSource solveCancellation, CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                await Task.Delay(TimeSpan.FromSeconds(Math.Max(5, leaseSeconds / 3)), cancellationToken);
                var cancelRequested = await HeartbeatAsync(job, cancellationToken);
                if (cancelRequested) solveCancellation.Cancel();
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Heartbeat failed for generation job {JobUuid}.", job.JobUuid);
            solveCancellation.Cancel();
        }
    }

    private async Task<bool> HeartbeatAsync(LeasedGenerationJob job, CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var entity = await LockActiveLeaseAsync(db, job, cancellationToken)
            ?? throw new InvalidOperationException("Generation job lease is invalid or expired.");
        var now = DateTime.UtcNow;
        entity.HeartbeatAt = now;
        entity.LeasedUntil = now.AddSeconds(leaseSeconds);
        entity.UpdatedAt = now;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return entity.CancelRequestedAt.HasValue;
    }

    private async Task<bool> IsCancellationRequestedAsync(LeasedGenerationJob job, CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db.ScheduleGenerationJobs.AsNoTracking()
            .Where(item => item.Uuid == job.JobUuid && item.Status == "leased"
                && item.LeasedByWorkerId == workerId && item.LeaseToken == job.LeaseToken)
            .Select(item => item.CancelRequestedAt.HasValue)
            .SingleOrDefaultAsync(cancellationToken);
    }

    private async Task CompleteAsync(LeasedGenerationJob job, SolveResult result, CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var entity = await LockActiveLeaseAsync(db, job, cancellationToken)
            ?? throw new InvalidOperationException("Generation job lease is invalid or expired.");
        var now = DateTime.UtcNow;
        entity.Status = entity.CancelRequestedAt.HasValue ? "cancelled" : result.Status switch
        {
            "feasible" => "result_ready",
            "infeasible" => "infeasible",
            "timed_out" => "timed_out",
            _ => throw new InvalidOperationException("Solver returned an unsupported status.")
        };
        entity.ResultEntries = entity.Status == "result_ready" ? JsonSerializer.Serialize(result.Entries, JsonOptions) : null;
        entity.ResultMetrics = JsonSerializer.Serialize(new
        {
            elapsed_ms = result.ElapsedMs,
            explored_nodes = result.ExploredNodes,
            objective_value = result.ObjectiveValue
        }, JsonOptions);
        entity.LeasedByWorkerId = null;
        entity.LeaseToken = null;
        entity.LeasedUntil = null;
        entity.HeartbeatAt = now;
        entity.CompletedAt = entity.Status == "result_ready" ? null : now;
        entity.UpdatedAt = now;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task FailAsync(LeasedGenerationJob job, string failureCode, bool retryable, CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var entity = await LockActiveLeaseAsync(db, job, cancellationToken);
        if (entity is null) return;
        var now = DateTime.UtcNow;
        var shouldRetry = retryable && entity.AttemptCount < entity.MaxAttempts && !entity.CancelRequestedAt.HasValue;
        entity.Status = entity.CancelRequestedAt.HasValue ? "cancelled" : shouldRetry ? "queued" : "failed";
        entity.FailureCode = entity.CancelRequestedAt.HasValue ? null : failureCode;
        entity.AvailableAt = shouldRetry ? now.AddSeconds(Math.Min(300, 15 * entity.AttemptCount)) : entity.AvailableAt;
        entity.CompletedAt = shouldRetry ? null : now;
        entity.LeasedByWorkerId = null;
        entity.LeaseToken = null;
        entity.LeasedUntil = null;
        entity.UpdatedAt = now;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private async Task<ScheduleGenerationJob?> LockActiveLeaseAsync(
        AppDbContext db, LeasedGenerationJob job, CancellationToken cancellationToken) =>
        (await db.ScheduleGenerationJobs.FromSqlInterpolated($"""
            SELECT * FROM app.schedule_generation_jobs
            WHERE uuid = {job.JobUuid} AND status = 'leased' AND leased_by_worker_id = {workerId}
                AND lease_token = {job.LeaseToken} AND leased_until >= now()
            FOR UPDATE
            """).ToListAsync(cancellationToken)).SingleOrDefault();

    private sealed record LeasedGenerationJob(Guid JobUuid, Guid SchoolUuid, Guid AcademicTermUuid,
        string SolverKind, string ProblemSnapshot, Guid LeaseToken, short AttemptNumber, bool UseAdvancedSolver);
}
