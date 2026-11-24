// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Common;

namespace Flowe.Domain.Sessions;

/// <summary>A user signed in successfully and got a session (audited per requirements §10.2).</summary>
public sealed record UserSignedIn(Guid UserId, Guid SessionId) : IDomainEvent;
