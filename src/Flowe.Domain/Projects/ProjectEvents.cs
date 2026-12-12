// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Common;

namespace Flowe.Domain.Projects;

/// <summary>
/// The project's name, description or color changed (requirements §7.1). A field that didn't
/// change has no values; the description's text isn't carried, because the activity log records
/// only that it changed (requirements §10.1). <c>Name</c> is the name after the change.
/// </summary>
public sealed record ProjectUpdated(
    Guid ProjectId,
    string Name,
    string? OldName,
    string? NewName,
    bool DescriptionChanged,
    PaletteColor? OldColor,
    PaletteColor? NewColor) : IDomainEvent;

/// <summary>Another member became the Owner, and the previous Owner an Admin (requirements §7.1).</summary>
/// <param name="ProjectId">The project.</param>
/// <param name="ProjectName">The project's name, the label of the activity entry.</param>
/// <param name="PreviousOwnerId">The previous Owner, now an Admin.</param>
/// <param name="NewOwnerId">The new Owner.</param>
/// <param name="NewOwnerFormerRoleId">The role the new Owner had before.</param>
public sealed record OwnershipTransferred(
    Guid ProjectId,
    string ProjectName,
    Guid PreviousOwnerId,
    Guid NewOwnerId,
    Guid NewOwnerFormerRoleId) : IDomainEvent;

/// <summary>
/// The project is deleted with all its content (requirements §7.1). Its activity log goes with it,
/// so the deletion is recorded in the audit log, with the project's key and name and its Owner.
/// </summary>
public sealed record ProjectDeleted(Guid ProjectId, string Key, string Name, Guid OwnerId) : IDomainEvent;

/// <summary>A project tag was created in the project settings (requirements §7.1).</summary>
public sealed record ProjectTagCreated(Guid ProjectId, Guid TagId, string Name) : IDomainEvent;

/// <summary>A project tag got a new name.</summary>
public sealed record ProjectTagRenamed(Guid ProjectId, Guid TagId, string OldName, string NewName) : IDomainEvent;

/// <summary>A project tag got a new color; <paramref name="Name"/> is its name at the time.</summary>
public sealed record ProjectTagRecolored(Guid ProjectId, Guid TagId, string Name, PaletteColor OldColor, PaletteColor NewColor) : IDomainEvent;

/// <summary>A project tag was deleted, for good (requirements §7.1).</summary>
public sealed record ProjectTagDeleted(Guid ProjectId, Guid TagId, string Name) : IDomainEvent;
