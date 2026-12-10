// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;
using Flowe.Application.Projects;

namespace Flowe.Application.Members.AcceptInvitation;

/// <summary>
/// The signed-in user accepts one of their own invitations and becomes a member with the offered
/// role (requirements §7.4). Answers with the project, as the home page shows it.
/// </summary>
/// <param name="InvitationId">The invitation, which must be the user's own.</param>
public sealed record AcceptInvitation(Guid InvitationId) : ICommand<ProjectSummary>, IUserRequest;
