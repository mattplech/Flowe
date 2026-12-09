// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Api.Http;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Application.Invites.CreateInviteLink;
using Flowe.Application.Invites.ListInvites;
using Flowe.Application.Invites.RevokeInviteLink;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;

namespace Flowe.Api.V1.Admin;

/// <summary>The admin area's Invites section (requirements §6.3, §6.8), for users with ManageInvites.</summary>
internal static class InviteEndpoints
{
    public static void MapInviteEndpoints(this IEndpointRouteBuilder api)
    {
        var group = api.MapGroup("/admin/invites").WithTags("Admin");

        group.MapGet("", ListAsync)
            .WithName("ListInvites")
            .WithSummary("Active invite links, newest first, and used ones with who used them, most recently used first.")
            .WithDescription("Needs ManageInvites. Every call is recorded in the audit log.")
            .Produces<InviteList>()
            .ProducesErrors(401, 403, 409, 429);

        group.MapPost("", CreateAsync)
            .WithName("CreateInviteLink")
            .WithSummary("Creates a single-use invite link. The link is in this response only; Flowe keeps just a hash of it.")
            .WithDescription("Needs ManageInvites and re-authentication within the last 15 minutes. Browser only.")
            .Produces<NewInviteLink>(StatusCodes.Status201Created)
            .ProducesErrors(400, 401, 403, 409, 429);

        group.MapDelete("/{inviteLinkId:guid}", RevokeAsync)
            .WithName("RevokeInviteLink")
            .WithSummary("Revokes an unused invite link, which deletes it.")
            .WithDescription("Needs ManageInvites. Browser only.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesErrors(401, 403, 404, 409, 429, 503);
    }

    private static async Task<IResult> ListAsync(
        IQueryHandler<ListInvites, InviteList> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new ListInvites(), cancellationToken)).ToHttpResult(http, Results.Ok);

    private static async Task<IResult> CreateAsync(
        CreateInviteLink request,
        ICommandHandler<CreateInviteLink, CreatedInviteLink> handler,
        IOptions<PublicUrlOptions> publicUrl,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(request, cancellationToken)).ToHttpResult(http, created =>
            Results.Created(
                (string?)null,
                new NewInviteLink(created.Id, LinkFor(publicUrl.Value, created.Token), created.ExpiresAt)));

    private static async Task<IResult> RevokeAsync(
        Guid inviteLinkId,
        ICommandHandler<RevokeInviteLink, Unit> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new RevokeInviteLink(inviteLinkId), cancellationToken)).ToHttpResult(http, _ => Results.NoContent());

    /// <summary>
    /// The token goes after <c>#</c>, which browsers never send to any server, so it can't end up in
    /// a log on the way (ADR 0029).
    /// </summary>
    private static Uri LinkFor(PublicUrlOptions publicUrl, string token) =>
        new($"{publicUrl.BaseUrl!.AbsoluteUri.TrimEnd('/')}/register#invite={token}");
}

/// <param name="Id">The link's ID, under which the admin area lists it.</param>
/// <param name="Url">The link to hand over, shown this once.</param>
/// <param name="ExpiresAt">When the link stops working, unless it has been used.</param>
internal sealed record NewInviteLink(Guid Id, Uri Url, DateTimeOffset ExpiresAt)
{
    /// <summary>Keeps the link out of anything that prints the response.</summary>
    public override string ToString() => $"{nameof(NewInviteLink)} {{ {nameof(Id)} = {Id} }}";
}
