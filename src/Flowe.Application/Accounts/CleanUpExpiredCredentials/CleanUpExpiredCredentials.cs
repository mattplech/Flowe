// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;

namespace Flowe.Application.Accounts.CleanUpExpiredCredentials;

/// <summary>
/// The hourly credential cleanup job (architecture: Background jobs). It deletes expired sessions;
/// pending sign-ins, tokens and links join it as they arrive. Safe to run twice.
/// </summary>
public sealed record CleanUpExpiredCredentials : ICommand<CredentialCleanup>, IInternalRequest;
