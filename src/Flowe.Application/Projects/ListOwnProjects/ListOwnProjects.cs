// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;

namespace Flowe.Application.Projects.ListOwnProjects;

/// <summary>
/// Every project the user is a member of, most recently changed first, for the home page
/// (requirements §13.8). A small list, so it is returned whole (requirements §11).
/// </summary>
public sealed record ListOwnProjects : IQuery<IReadOnlyList<ProjectSummary>>, IUserRequest;
