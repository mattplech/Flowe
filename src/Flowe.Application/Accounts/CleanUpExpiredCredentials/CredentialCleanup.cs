// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Accounts.CleanUpExpiredCredentials;

/// <summary>What one run deleted, for the application log.</summary>
public sealed record CredentialCleanup(int ExpiredSessions, int ExpiredInviteLinks);
