// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Reflection;
using System.Runtime.ExceptionServices;
using Flowe.Application.Common.Events;
using Flowe.Application.Common.Persistence;
using Flowe.Domain.Common;
using Flowe.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Flowe.Infrastructure.Persistence;

/// <summary>
/// One command's transaction (ADR 0006, ADR 0007). The transaction begins when a repository first
/// uses the database, with a lock timeout, so a stuck lock becomes <c>server.busy</c> instead of a
/// hanging request. Committing writes the log entries of the domain events in the same transaction,
/// and last of all the projects' last change times (ADR 0042).
/// </summary>
internal sealed partial class UnitOfWork(
    FloweDbContext db,
    ActivityLog activityLog,
    IServiceProvider services,
    ILogger<UnitOfWork> logger) : IUnitOfWork
{
    private static readonly MethodInfo DispatchMethod =
        typeof(UnitOfWork).GetMethod(nameof(DispatchAsync), BindingFlags.NonPublic | BindingFlags.Static)!;

    private readonly List<IDomainEvent> _recordedEvents = [];
    private bool _open;
    private bool _committed;

    public IAsyncDisposable Open()
    {
        if (_open)
        {
            throw new InvalidOperationException("A request runs one command, with one unit of work.");
        }

        _open = true;
        return new Scope(this);
    }

    /// <summary>Repositories call this before they use the database, so a command reads and writes in one transaction.</summary>
    public async Task EnsureTransactionAsync(CancellationToken cancellationToken)
    {
        if (!_open || db.Database.CurrentTransaction is not null)
        {
            return;
        }

        await db.Database.BeginTransactionAsync(cancellationToken);
        await db.Database.ExecuteSqlAsync($"SET LOCAL lock_timeout = '5s'", cancellationToken);
    }

    public void Record(IDomainEvent domainEvent) => _recordedEvents.Add(domainEvent);

    public async Task CommitAsync(CancellationToken cancellationToken)
    {
        if (!_open || _committed)
        {
            throw new InvalidOperationException("A command commits once, inside the unit of work the pipeline opened for it.");
        }

        await EnsureTransactionAsync(cancellationToken);
        var events = CollectEvents();

        // The log writers add their entries to this transaction. They raise no events of their own.
        foreach (var domainEvent in events)
        {
            await DispatchAsync(typeof(IInTransactionEventHandler<>), domainEvent, cancellationToken);
        }

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is ServerBusyException busy)
        {
            ExceptionDispatchInfo.Throw(busy);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: { } constraint,
        } && UniqueConstraints.ErrorCodeOf(constraint) is { } errorCode)
        {
            throw new UniqueConstraintViolationException($"The unique constraint {constraint} refused the change.", errorCode, exception);
        }

        await activityLog.WriteLastChangesAsync(cancellationToken);
        await db.Database.CommitTransactionAsync(cancellationToken);
        db.LockOrder.Reset();
        _committed = true;

        foreach (var domainEvent in events)
        {
            try
            {
                await DispatchAsync(typeof(IAfterCommitEventHandler<>), domainEvent, cancellationToken);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                // The change has committed. Clients recover from a missed after-commit effect by reloading.
                LogAfterCommitFailed(logger, domainEvent.GetType().Name, exception);
            }
        }
    }

    private List<IDomainEvent> CollectEvents()
    {
        List<IDomainEvent> events =
        [
            .. db.ChangeTracker.Entries<AggregateRoot>().SelectMany(entry => entry.Entity.PullEvents()),
            .. _recordedEvents,
        ];
        _recordedEvents.Clear();
        return events;
    }

    private Task DispatchAsync(Type handlerType, IDomainEvent domainEvent, CancellationToken cancellationToken) =>
        (Task)DispatchMethod.MakeGenericMethod(domainEvent.GetType())
            .Invoke(null, BindingFlags.DoNotWrapExceptions, null, [services, handlerType, domainEvent, cancellationToken], null)!;

    private static async Task DispatchAsync<TEvent>(
        IServiceProvider services,
        Type handlerType,
        TEvent domainEvent,
        CancellationToken cancellationToken)
        where TEvent : IDomainEvent
    {
        if (handlerType == typeof(IInTransactionEventHandler<>))
        {
            foreach (var handler in services.GetServices<IInTransactionEventHandler<TEvent>>())
            {
                await handler.HandleAsync(domainEvent, cancellationToken);
            }
        }
        else
        {
            foreach (var handler in services.GetServices<IAfterCommitEventHandler<TEvent>>())
            {
                await handler.HandleAsync(domainEvent, cancellationToken);
            }
        }
    }

    private async ValueTask CloseAsync()
    {
        _open = false;
        if (db.Database.CurrentTransaction is { } transaction)
        {
            // Whatever wasn't committed is rolled back, which also releases its locks.
            await transaction.RollbackAsync();
        }

        db.LockOrder.Reset();
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "An after-commit handler of {Event} failed; the change itself was committed.")]
    private static partial void LogAfterCommitFailed(ILogger logger, string @event, Exception exception);

    private sealed class Scope(UnitOfWork unitOfWork) : IAsyncDisposable
    {
        public ValueTask DisposeAsync() => unitOfWork.CloseAsync();
    }
}
