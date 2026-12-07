// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Common.Authorization;

/// <summary>
/// The access the authorization step resolved for the current project request, one instance per
/// scope. Handlers of project requests read the authorized project from it.
/// </summary>
public sealed class ProjectAccessContext
{
    private ProjectAccess? _access;

    public ProjectAccess Access => _access
        ?? throw new InvalidOperationException("Only project requests have project access, once authorization has resolved it.");

    internal void Set(ProjectAccess access)
    {
        if (_access is not null)
        {
            throw new InvalidOperationException("The project access of a request is set once.");
        }

        _access = access;
    }
}
