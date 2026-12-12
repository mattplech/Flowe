// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Globalization;
using Flowe.Domain.Common;

namespace Flowe.Domain.Tags;

/// <summary>
/// All tags of one project, those in the trash included, for the rules that concern them together:
/// unique names, the tag limit and restoring a tag by its name (requirements §5.5, §8.6). The use case loads them under the
/// project's lock, so no other request can add or rename a tag meanwhile (architecture: Concurrency).
/// </summary>
public sealed class TagCatalog
{
    private readonly List<Tag> _tags;

    public TagCatalog(Guid projectId, IEnumerable<Tag> tags)
    {
        ProjectId = projectId;
        _tags = [.. tags];
        if (_tags.Any(tag => tag.ProjectId != projectId))
        {
            throw new ArgumentException("Every tag belongs to the project.", nameof(tags));
        }
    }

    public static DomainError LimitReached { get; } = new(
        "tag.limit_reached",
        string.Create(CultureInfo.InvariantCulture, $"A project can have at most {Tag.MaxPerProject} tags. Delete one to add another."));

    public static DomainError NameTaken { get; } =
        new("tag.name_taken", "Another tag of this project already has this name.");

    /// <summary>Renaming a tag to the name of a tag in the trash, which the user may restore instead (requirements §8.6).</summary>
    public static DomainError NameInTrash { get; } =
        new("tag.name_in_trash", "A tag with this name is in the trash. Restore it, or choose another name.");

    public Guid ProjectId { get; }

    public IReadOnlyList<Tag> All => _tags;

    /// <summary>A tag outside the trash.</summary>
    public Tag? Find(Guid tagId) => _tags.Find(tag => tag.Id == tagId && !tag.IsInTrash);

    /// <summary>A tag in the trash.</summary>
    public Tag? FindInTrash(Guid tagId) => _tags.Find(tag => tag.Id == tagId && tag.IsInTrash);

    /// <summary>The tag in the trash with this name, regardless of letter case, which may be restored instead of taking the name (requirements §8.6).</summary>
    public Tag? FindInTrash(TagName name) => _tags.Find(tag => tag.IsInTrash && tag.Name.SameAs(name));

    /// <summary>
    /// Whether a tag, other than the one renamed, already has this name, regardless of letter case:
    /// <see cref="NameInTrash"/> when that tag is in the trash, <see cref="NameTaken"/> otherwise.
    /// </summary>
    public DomainError? CheckName(TagName name, Guid? renamedTagId = null) =>
        _tags.Find(tag => tag.Id != renamedTagId && tag.Name.SameAs(name)) switch
        {
            null => null,
            { IsInTrash: true } => NameInTrash,
            _ => NameTaken,
        };

    /// <summary>
    /// Creates a tag with a name no other tag of the project has, within the tag limit. When a tag
    /// in the trash has the name, that tag is restored instead, with its places on tasks, and takes
    /// the new name's spelling and color (requirements §8.6); it is the one returned.
    /// </summary>
    public DomainResult<Tag> Add(Guid id, TagName name, PaletteColor color, DateTimeOffset now)
    {
        if (_tags.Find(tag => tag.IsInTrash && tag.Name.SameAs(name)) is { } trashed)
        {
            trashed.Restore();
            trashed.Update(name, color, expectedVersion: null);
            return trashed;
        }

        if (CheckName(name) is { } nameError)
        {
            return nameError;
        }

        if (_tags.Count >= Tag.MaxPerProject)
        {
            return LimitReached;
        }

        var tag = Tag.Created(id, ProjectId, name, color, now);
        _tags.Add(tag);
        return tag;
    }
}
