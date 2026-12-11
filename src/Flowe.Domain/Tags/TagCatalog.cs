// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Globalization;
using Flowe.Domain.Common;

namespace Flowe.Domain.Tags;

/// <summary>
/// All tags of one project, those in the trash included, for the rules that concern them together:
/// unique names and the tag limit (requirements §5.5, §8.6). The use case loads them under the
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

    public Guid ProjectId { get; }

    public IReadOnlyList<Tag> All => _tags;

    public Tag? Find(Guid tagId) => _tags.Find(tag => tag.Id == tagId);

    /// <summary>Whether a tag, other than the one renamed, already has this name, regardless of letter case.</summary>
    public DomainError? CheckName(TagName name, Guid? renamedTagId = null) =>
        _tags.Any(tag => tag.Id != renamedTagId && tag.Name.SameAs(name)) ? NameTaken : null;

    /// <summary>Creates a tag with a name no other tag of the project has, within the tag limit.</summary>
    public DomainResult<Tag> Add(Guid id, TagName name, PaletteColor color, DateTimeOffset now)
    {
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
