// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Common;

namespace Flowe.Domain.Settings;

/// <summary>First-run setup created the first Super Admin (requirements §6.2, audited per §10.2).</summary>
public sealed record SetupCompleted(Guid SuperAdminId) : IDomainEvent;
