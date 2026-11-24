// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;
using Flowe.Application.Jobs;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Flowe.Infrastructure.Jobs;

/// <summary>
/// Runs each background job at startup and then on its interval (ADR 0020). Timers use
/// <see cref="TimeProvider"/>, so tests can fast-forward. A failing job is logged and runs again at
/// its next interval; it never stops the others.
/// </summary>
internal sealed partial class JobScheduler(
    IServiceScopeFactory scopeFactory,
    TimeProvider timeProvider,
    ILogger<JobScheduler> logger) : BackgroundService
{
    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        Task.WhenAll(BackgroundJobs.All.Select(job => RunOnScheduleAsync(job, stoppingToken)));

    private async Task RunOnScheduleAsync(JobDefinition job, CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(job.Interval, timeProvider);
        do
        {
            await RunOnceAsync(job, stoppingToken);
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task RunOnceAsync(JobDefinition job, CancellationToken stoppingToken)
    {
        var started = timeProvider.GetTimestamp();
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            scope.ServiceProvider.GetRequiredService<ActorContext>().Set(Actor.BackgroundJobs);
            var outcome = await job.RunAsync(scope.ServiceProvider, stoppingToken);
            var elapsed = timeProvider.GetElapsedTime(started).TotalMilliseconds;
            if (outcome.Succeeded)
            {
                LogSucceeded(logger, job.Name, outcome.Summary, elapsed);
            }
            else
            {
                LogRefused(logger, job.Name, outcome.Summary, elapsed);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
        {
            LogFailed(logger, job.Name, exception);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Job {Job} succeeded in {Elapsed:0.0} ms: {Outcome}")]
    private static partial void LogSucceeded(ILogger logger, string job, string outcome, double elapsed);

    [LoggerMessage(Level = LogLevel.Error, Message = "Job {Job} was refused with {ErrorCode} after {Elapsed:0.0} ms")]
    private static partial void LogRefused(ILogger logger, string job, string errorCode, double elapsed);

    [LoggerMessage(Level = LogLevel.Error, Message = "Job {Job} failed; it runs again at its next interval")]
    private static partial void LogFailed(ILogger logger, string job, Exception exception);
}
