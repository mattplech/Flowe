// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Common;

namespace Flowe.Domain.Projects;

/// <summary>A user created a project and became its Owner (requirements §7.1, recorded per §10.1).</summary>
public sealed record ProjectCreated(Guid ProjectId, string Key, string Name) : IDomainEvent;
