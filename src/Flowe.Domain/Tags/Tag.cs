// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Common;

namespace Flowe.Domain.Tags;

/// <summary>
/// A tag of a project's tasks (requirements §8.6), not to be confused with the project's own
/// project tags (requirements §7.1). Names are unique within the project, and the project has at
/// most <see cref="MaxPerProject"/> tags, which <see cref="TagCatalog"/> checks under the project's lock.
/// </summary>
public sealed class Tag : AggregateRoot
{
    /// <summary>Tags per project, those in the trash included (architecture: Limits).</summary>
    public const int MaxPerProject = 200;

    /// <summary>For EF Core, which sets the properties itself.</summary>
    private Tag()
    {
    }

    public Guid Id { get; private set; }

    public Guid ProjectId { get; private set; }

    public TagName Name { get; private set; } = null!;

    /// <summary>A color of the tag palette (requirements §8.6).</summary>
    public PaletteColor Color { get; private set; }

    /// <summary>When the tag was created; the project settings list tags in this order.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>
    /// When the tag went to the trash (requirements §8.8). It keeps its places on tasks there, hidden
    /// until it is restored (requirements §8.6).
    /// </summary>
    public DateTimeOffset? DeletedAt { get; private set; }

    /// <summary>Who moved the tag to the trash.</summary>
    public Guid? DeletedBy { get; private set; }

    /// <summary>Whether the tag is in the trash.</summary>
    public bool IsInTrash => DeletedAt is not null;

    /// <summary>Increases with every change to the name or the color, for conflict detection (ADR 0007).</summary>
    public int Version { get; private set; }

    /// <summary>Increases with every change, for ordering live updates (ADR 0007).</summary>
    public long Revision { get; private set; }

    /// <summary>Changes the name and the color; either may stay as it is.</summary>
    /// <param name="name">The new name, or none to keep it.</param>
    /// <param name="color">The new color, or none to keep it.</param>
    /// <param name="expectedVersion">
    /// The version the change was made on. When it is given and the tag has changed since, the
    /// change is refused with <see cref="Versions.Conflict"/> (requirements §9.1).
    /// </param>
    /// <remarks>Names are unique within the project, which <see cref="TagCatalog.CheckName"/> checks first.</remarks>
    public DomainResult Update(TagName? name, PaletteColor? color, int? expectedVersion)
    {
        if (expectedVersion is { } expected && expected != Version)
        {
            return Versions.Conflict;
        }

        var renamed = name is not null && name.Value != Name.Value;
        var recolored = color is { } newColor && newColor != Color;
        if (!renamed && !recolored)
        {
            return DomainResult.Success;
        }

        if (renamed)
        {
            Raise(new TagRenamed(ProjectId, Id, Name.Value, name!.Value));
            Name = name;
        }

        if (recolored)
        {
            Raise(new TagRecolored(ProjectId, Id, Name.Value, Color, color!.Value));
            Color = color.Value;
        }

        Version++;
        Revision++;
        return DomainResult.Success;
    }

    /// <summary>
    /// Moves the tag to the project's trash, which hides it from every task (requirements §8.6,
    /// §8.8). A tag already in the trash stays as it was.
    /// </summary>
    /// <param name="userId">Who deletes it.</param>
    /// <param name="now">The time of the deletion, from which the trash counts its 30 days.</param>
    public void MoveToTrash(Guid userId, DateTimeOffset now)
    {
        if (IsInTrash)
        {
            return;
        }

        DeletedAt = now;
        DeletedBy = userId;
        Revision++;
        Raise(new TagDeleted(ProjectId, Id, Name.Value));
    }

    /// <summary>
    /// Takes the tag out of the trash, which brings back its places on tasks (requirements §8.6).
    /// A tag that isn't in the trash stays as it is.
    /// </summary>
    public void Restore()
    {
        if (!IsInTrash)
        {
            return;
        }

        DeletedAt = null;
        DeletedBy = null;
        Revision++;
        Raise(new TagRestored(ProjectId, Id, Name.Value));
    }

    /// <summary>Records that the tag is deleted permanently, which removes it from every task; the repository removes the rows (requirements §8.8).</summary>
    public void Purge() => Raise(new TagPurged(ProjectId, Id, Name.Value));

    /// <summary>A new tag, which <see cref="TagCatalog.Add"/> checks against the project's other tags.</summary>
    internal static Tag Created(Guid id, Guid projectId, TagName name, PaletteColor color, DateTimeOffset now)
    {
        var tag = new Tag
        {
            Id = id,
            ProjectId = projectId,
            Name = name,
            Color = color,
            CreatedAt = now,
            Version = 1,
            Revision = 1,
        };
        tag.Raise(new TagCreated(projectId, id, name.Value));
        return tag;
    }
}
