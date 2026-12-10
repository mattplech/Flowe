// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;

namespace Flowe.Application.Projects.TransferOwnership;

/// <summary>
/// Makes another member the Owner; the previous Owner becomes an Admin (requirements §7.1). The new
/// Owner's project limit applies. Available in the browser only, after re-authentication
/// (requirements §6.4, §6.10); the web app asks for confirmation first (requirements §8.11).
/// </summary>
/// <param name="ProjectKeyOrId">The project, by key or internal ID.</param>
/// <param name="Transfer">The member who becomes the Owner.</param>
public sealed record TransferOwnership(string ProjectKeyOrId, OwnershipTransfer Transfer) : ICommand<Unit>, IProjectRequest
{
    public ProjectLocator Project => ProjectLocator.Parse(ProjectKeyOrId);
}

/// <summary>The member who becomes the Owner.</summary>
/// <param name="UserId">The member's user ID.</param>
public sealed record OwnershipTransfer(Guid UserId);
