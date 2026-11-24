// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;

namespace Flowe.Application.Accounts.SessionAuthentication;

/// <summary>A valid session cookie: who is acting, and the token the CSRF check compares with (ADR 0010).</summary>
public sealed record AuthenticatedSession(Actor Actor, string CsrfToken);
