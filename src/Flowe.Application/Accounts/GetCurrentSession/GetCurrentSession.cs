// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;

namespace Flowe.Application.Accounts.GetCurrentSession;

/// <summary>
/// The signed-in user and the session's CSRF token. The web app loads it first and keeps the token
/// only in memory (ADR 0010).
/// </summary>
public sealed record GetCurrentSession : IQuery<CurrentSession>, IUserRequest;
