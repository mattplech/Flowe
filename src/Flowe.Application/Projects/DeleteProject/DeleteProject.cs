// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;

namespace Flowe.Application.Projects.DeleteProject;

/// <summary>
/// Deletes a project for good, at once and without the trash, with all its content: columns, tasks,
/// members, invitations and its activity log (requirements §7.1). Its key is retired and never
/// given out again. Available in the browser only, after re-authentication (requirements §6.4,
/// §6.10); the web app asks for the project's name first (requirements §8.11). Recorded in the
/// audit log.
/// </summary>
/// <param name="ProjectKeyOrId">The project, by key or internal ID.</param>
public sealed record DeleteProject(string ProjectKeyOrId) : ICommand<Unit>, IProjectRequest
{
    public ProjectLocator Project => ProjectLocator.Parse(ProjectKeyOrId);
}
