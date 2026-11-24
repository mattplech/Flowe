// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Data.Common;
using System.Text.RegularExpressions;
using Flowe.Application.Common.Persistence;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Npgsql;

namespace Flowe.Infrastructure.Persistence.Locking;

/// <summary>
/// Turns the tags of <see cref="RowLocks"/> into locking clauses, after checking the lock order,
/// and turns a lock that wasn't granted within the lock timeout into <see cref="ServerBusyException"/>.
/// </summary>
internal sealed partial class RowLockInterceptor : DbCommandInterceptor
{
    public static RowLockInterceptor Instance { get; } = new();

    public override InterceptionResult<DbDataReader> ReaderExecuting(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<DbDataReader> result)
    {
        ApplyLock(command, eventData);
        return result;
    }

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        ApplyLock(command, eventData);
        return ValueTask.FromResult(result);
    }

    public override void CommandFailed(DbCommand command, CommandErrorEventData eventData) =>
        ThrowIfLockTimeout(eventData.Exception);

    public override Task CommandFailedAsync(
        DbCommand command,
        CommandErrorEventData eventData,
        CancellationToken cancellationToken = default)
    {
        ThrowIfLockTimeout(eventData.Exception);
        return Task.CompletedTask;
    }

    internal static void ThrowIfLockTimeout(Exception exception)
    {
        if (exception is PostgresException { SqlState: PostgresErrorCodes.LockNotAvailable })
        {
            throw new ServerBusyException("A row lock wasn't granted within the lock timeout.", exception);
        }
    }

    private static void ApplyLock(DbCommand command, CommandEventData eventData)
    {
        var tag = LockTag().Match(command.CommandText);
        if (!tag.Success)
        {
            return;
        }

        if (eventData.Context is not FloweDbContext context || context.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "Row locks last until the transaction ends, so only commands, inside their unit of work, can take them.");
        }

        context.LockOrder.Enter(Enum.Parse<LockLevel>(tag.Groups["level"].Value));
        command.CommandText = $"{command.CommandText.TrimEnd().TrimEnd(';')}\n{tag.Groups["clause"].Value}";
    }

    [GeneratedRegex(@"^-- flowe:lock:(?<level>\w+):(?<clause>FOR (NO KEY UPDATE|SHARE))\r?$", RegexOptions.Multiline)]
    private static partial Regex LockTag();
}
