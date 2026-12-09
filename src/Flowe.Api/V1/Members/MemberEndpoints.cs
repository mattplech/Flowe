// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Api.Http;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Application.Members;
using Flowe.Application.Members.AcceptInvitation;
using Flowe.Application.Members.ChangeInvitationRole;
using Flowe.Application.Members.ChangeMemberRole;
using Flowe.Application.Members.DeclineInvitation;
using Flowe.Application.Members.InviteMember;
using Flowe.Application.Members.LeaveProject;
using Flowe.Application.Members.ListMembers;
using Flowe.Application.Members.ListOwnInvitations;
using Flowe.Application.Members.ListProjectInvitations;
using Flowe.Application.Members.RemoveMember;
using Flowe.Application.Members.RevokeInvitation;
using Flowe.Application.Members.SearchInvitees;
using Flowe.Application.Projects;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Flowe.Api.V1.Members;

/// <summary>
/// Members and project invitations (requirements §7.4). Changes of membership are available in
/// the browser only; listing members and invitations works on every channel (requirements §6.10).
/// </summary>
internal static class MemberEndpoints
{
    private const string BrowserOnly = "Available in the browser only (requirements §6.10).";

    public static void MapMemberEndpoints(this IEndpointRouteBuilder api)
    {
        var project = api.MapGroup("/projects/{project}").WithTags("Members");

        project.MapGet("/members", ListMembersAsync)
            .WithName("ListMembers")
            .WithSummary("The project's members with their roles, highest role first.")
            .Produces<IReadOnlyList<MemberSummary>>()
            .ProducesErrors(401, 403, 404, 409, 429);

        project.MapPatch("/members/{userId:guid}", ChangeRoleAsync)
            .WithName("ChangeMemberRole")
            .WithSummary("Gives a member ranked below you a role ranked below yours.")
            .WithDescription($"A role that can't be assigned to tasks, such as viewer, also unassigns the member from every task of the project. {BrowserOnly}")
            .Produces<MemberSummary>()
            .ProducesErrors(400, 401, 403, 404, 409, 429, 503);

        project.MapDelete("/members/{userId:guid}", RemoveAsync)
            .WithName("RemoveMember")
            .WithSummary("Removes a member ranked below you, and unassigns them from every task of the project.")
            .WithDescription(BrowserOnly)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesErrors(401, 403, 404, 409, 429, 503);

        project.MapPost("/leave", LeaveAsync)
            .WithName("LeaveProject")
            .WithSummary("You leave the project, and are unassigned from its tasks. The Owner can't leave.")
            .WithDescription(BrowserOnly)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesErrors(401, 403, 404, 409, 429, 503);

        project.MapGet("/invitations", ListInvitationsAsync)
            .WithName("ListProjectInvitations")
            .WithSummary("The project's pending invitations; needs ManageMembers.")
            .Produces<IReadOnlyList<PendingInvitation>>()
            .ProducesErrors(401, 403, 404, 409, 429);

        project.MapGet("/invitees", SearchAsync)
            .WithName("SearchInvitees")
            .WithSummary("Active users whose username or display name contains the text, marked as members or invited ones; at most 20.")
            .WithDescription($"Rate-limited per user: 60 searches a minute by default. {BrowserOnly}")
            .Produces<IReadOnlyList<Invitee>>()
            .ProducesErrors(400, 401, 403, 404, 409, 429);

        project.MapPost("/invitations", InviteAsync)
            .WithName("InviteMember")
            .WithSummary("Invites an active user with a role ranked below yours; viewer when left out.")
            .WithDescription($"The user becomes a member only by accepting. {BrowserOnly}")
            .Produces<PendingInvitation>(StatusCodes.Status201Created)
            .ProducesErrors(400, 401, 403, 404, 409, 429, 503);

        project.MapPatch("/invitations/{invitationId:guid}", ChangeInvitationRoleAsync)
            .WithName("ChangeInvitationRole")
            .WithSummary("Changes the role a pending invitation offers, within the rank rules.")
            .WithDescription(BrowserOnly)
            .Produces<PendingInvitation>()
            .ProducesErrors(400, 401, 403, 404, 409, 429, 503);

        project.MapDelete("/invitations/{invitationId:guid}", RevokeAsync)
            .WithName("RevokeInvitation")
            .WithSummary("Revokes a pending invitation that offers a role ranked below yours.")
            .WithDescription(BrowserOnly)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesErrors(401, 403, 404, 409, 429, 503);

        var own = api.MapGroup("/me/invitations").WithTags("Members");

        own.MapGet("", ListOwnAsync)
            .WithName("ListOwnInvitations")
            .WithSummary("Your pending project invitations, newest first.")
            .Produces<IReadOnlyList<OwnInvitation>>()
            .ProducesErrors(401, 403, 409, 429);

        own.MapPost("/{invitationId:guid}/accept", AcceptAsync)
            .WithName("AcceptInvitation")
            .WithSummary("Accepts one of your invitations: you become a member with the offered role.")
            .WithDescription(BrowserOnly)
            .Produces<ProjectSummary>()
            .ProducesErrors(401, 403, 404, 409, 429, 503);

        own.MapPost("/{invitationId:guid}/decline", DeclineAsync)
            .WithName("DeclineInvitation")
            .WithSummary("Declines one of your invitations, which removes it. Nobody is notified.")
            .WithDescription(BrowserOnly)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesErrors(401, 403, 404, 409, 429, 503);
    }

    private static async Task<IResult> ListMembersAsync(
        string project,
        IQueryHandler<ListMembers, IReadOnlyList<MemberSummary>> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new ListMembers(project), cancellationToken)).ToHttpResult(http, Results.Ok);

    private static async Task<IResult> ChangeRoleAsync(
        string project,
        Guid userId,
        RoleChange change,
        ICommandHandler<ChangeMemberRole, MemberSummary> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new ChangeMemberRole(project, userId, change), cancellationToken)).ToHttpResult(http, Results.Ok);

    private static async Task<IResult> RemoveAsync(
        string project,
        Guid userId,
        ICommandHandler<RemoveMember, Unit> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new RemoveMember(project, userId), cancellationToken)).ToHttpResult(http, _ => Results.NoContent());

    private static async Task<IResult> LeaveAsync(
        string project,
        ICommandHandler<LeaveProject, Unit> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new LeaveProject(project), cancellationToken)).ToHttpResult(http, _ => Results.NoContent());

    private static async Task<IResult> ListInvitationsAsync(
        string project,
        IQueryHandler<ListProjectInvitations, IReadOnlyList<PendingInvitation>> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new ListProjectInvitations(project), cancellationToken)).ToHttpResult(http, Results.Ok);

    private static async Task<IResult> SearchAsync(
        string project,
        string? text,
        IQueryHandler<SearchInvitees, IReadOnlyList<Invitee>> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new SearchInvitees(project, text ?? ""), cancellationToken)).ToHttpResult(http, Results.Ok);

    private static async Task<IResult> InviteAsync(
        string project,
        NewInvitation invitation,
        ICommandHandler<InviteMember, PendingInvitation> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new InviteMember(project, invitation), cancellationToken))
            .ToHttpResult(http, created => Results.Created((string?)null, created));

    private static async Task<IResult> ChangeInvitationRoleAsync(
        string project,
        Guid invitationId,
        RoleChange change,
        ICommandHandler<ChangeInvitationRole, PendingInvitation> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new ChangeInvitationRole(project, invitationId, change), cancellationToken)).ToHttpResult(http, Results.Ok);

    private static async Task<IResult> RevokeAsync(
        string project,
        Guid invitationId,
        ICommandHandler<RevokeInvitation, Unit> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new RevokeInvitation(project, invitationId), cancellationToken)).ToHttpResult(http, _ => Results.NoContent());

    private static async Task<IResult> ListOwnAsync(
        IQueryHandler<ListOwnInvitations, IReadOnlyList<OwnInvitation>> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new ListOwnInvitations(), cancellationToken)).ToHttpResult(http, Results.Ok);

    private static async Task<IResult> AcceptAsync(
        Guid invitationId,
        ICommandHandler<AcceptInvitation, ProjectSummary> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new AcceptInvitation(invitationId), cancellationToken)).ToHttpResult(http, Results.Ok);

    private static async Task<IResult> DeclineAsync(
        Guid invitationId,
        ICommandHandler<DeclineInvitation, Unit> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new DeclineInvitation(invitationId), cancellationToken)).ToHttpResult(http, _ => Results.NoContent());
}
