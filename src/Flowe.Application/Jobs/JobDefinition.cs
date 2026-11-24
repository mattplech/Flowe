// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;

namespace Flowe.Application.Jobs;

/// <summary>
/// A background job: an internal use case, run on an interval as the System actor (ADR 0020).
/// The scheduler resolves the handler in a scope of its own, so the job goes through the pipeline
/// like every other request.
/// </summary>
public sealed class JobDefinition
{
    private JobDefinition(string name, TimeSpan interval, Func<IServiceProvider, CancellationToken, Task<JobOutcome>> run)
    {
        Name = name;
        Interval = interval;
        RunAsync = run;
    }

    public string Name { get; }

    public TimeSpan Interval { get; }

    /// <summary>Runs the job once, with the services of the scope the scheduler created for it.</summary>
    public Func<IServiceProvider, CancellationToken, Task<JobOutcome>> RunAsync { get; }

    public static JobDefinition For<TCommand, TResult>(string name, TimeSpan interval, TCommand command)
        where TCommand : ICommand<TResult>, IInternalRequest =>
        new(name, interval, async (services, cancellationToken) =>
        {
            var handler = (ICommandHandler<TCommand, TResult>?)services.GetService(typeof(ICommandHandler<TCommand, TResult>))
                ?? throw new InvalidOperationException($"No handler is registered for {typeof(TCommand).Name}.");
            var result = await handler.HandleAsync(command, cancellationToken);
            return result.IsSuccess
                ? new JobOutcome(true, result.Value?.ToString() ?? "")
                : new JobOutcome(false, result.Error.Code);
        });
}
