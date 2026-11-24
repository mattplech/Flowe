// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Integration.Tests.TestHost;
using Npgsql;

namespace Flowe.Integration.Tests.Persistence;

/// <summary>
/// The audit log is append-only, and the settings row is the owner's (architecture: Database roles).
/// The runtime role can't get around either, so neither can an SQL injection or a bug.
/// </summary>
public sealed class AuditLogProtectionTests(FloweApp app) : IClassFixture<FloweApp>, IAsyncLifetime
{
    private static readonly Guid EntryId = Guid.Parse("01930000-0000-7000-8000-000000000001");

    public async ValueTask InitializeAsync() =>
        await app.ExecuteAsAppAsync($"""
            INSERT INTO audit_log (id, occurred_at, actor_channel, action)
            VALUES ({EntryId}, now(), 'browser', 'test.entry')
            ON CONFLICT DO NOTHING
            """);

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task The_runtime_role_cannot_change_audit_entries() =>
        await ShouldBeRefusedAsync(
            $"UPDATE audit_log SET action = 'tampered' WHERE id = {EntryId}",
            PostgresErrorCodes.InsufficientPrivilege);

    [Fact]
    public async Task The_trigger_refuses_deleting_audit_entries() =>
        await ShouldBeRefusedAsync($"DELETE FROM audit_log WHERE id = {EntryId}", PostgresErrorCodes.RaiseException);

    [Fact]
    public async Task The_runtime_role_cannot_empty_the_audit_log() =>
        await ShouldBeRefusedAsync($"TRUNCATE audit_log", PostgresErrorCodes.InsufficientPrivilege);

    [Fact]
    public async Task The_runtime_role_cannot_disable_the_trigger() =>
        await ShouldBeRefusedAsync($"ALTER TABLE audit_log DISABLE TRIGGER audit_log_append_only", PostgresErrorCodes.InsufficientPrivilege);

    [Fact]
    public async Task The_runtime_role_cannot_add_a_second_settings_row() =>
        await ShouldBeRefusedAsync($"INSERT INTO system_settings (id) VALUES (2)", PostgresErrorCodes.InsufficientPrivilege);

    [Fact]
    public async Task The_runtime_role_cannot_delete_the_settings_row() =>
        await ShouldBeRefusedAsync($"DELETE FROM system_settings", PostgresErrorCodes.InsufficientPrivilege);

    private async Task ShouldBeRefusedAsync(FormattableString sql, string sqlState)
    {
        var exception = await Should.ThrowAsync<PostgresException>(() => app.ExecuteAsAppAsync(sql));
        exception.SqlState.ShouldBe(sqlState);
    }
}
