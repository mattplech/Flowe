// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Common.Requests;

/// <summary>
/// Authorization kind: everything inside a project. The actor must be able to view the project,
/// otherwise it doesn't exist for them (404); then the policy's permission applies (403) (ADR 0003).
/// </summary>
public interface IProjectRequest
{
    /// <summary>The project the request is about, by key or ID.</summary>
    ProjectLocator Project { get; }
}
