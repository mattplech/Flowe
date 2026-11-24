// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Common;

namespace Flowe.Domain.Sessions;

/// <summary>
/// A sign-in attempt was refused (audited per requirements §10.2). <see cref="UserId"/> is empty
/// when the entered name belongs to no account; the entered name is kept either way, so the audit
/// log shows what was tried.
/// </summary>
public sealed record SignInFailed(Guid? UserId, string EnteredUsername) : IDomainEvent;
