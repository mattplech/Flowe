// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Accounts.SessionAuthentication;

namespace Flowe.Api.Authentication;

/// <summary>Marks a request as authenticated by its session cookie, for the CSRF check that cookies need.</summary>
internal sealed record SessionFeature(AuthenticatedSession Session);
