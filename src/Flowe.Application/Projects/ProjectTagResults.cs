// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Contracts;
using Flowe.Domain.Projects;

namespace Flowe.Application.Projects;

internal static class ProjectTagResults
{
    /// <summary>A project tag as the project settings show it.</summary>
    public static ProjectTagSummary Of(ProjectTag tag) => new(tag.Id, tag.Name.Value, tag.Color.ToContract(), tag.Version);
}
