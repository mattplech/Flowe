// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Common;
using Flowe.Domain.Tags;

namespace Flowe.Domain.Projects;

/// <summary>
/// A label on the project itself, shown on its card on the home page (requirements §7.1); not to
/// be confused with the tags of its tasks (requirements §8.6). Deleting one is permanent, without trash.
/// </summary>
public sealed class ProjectTag
{
    /// <summary>For EF Core, which sets the properties itself.</summary>
    private ProjectTag()
    {
    }

    internal ProjectTag(Guid id, int position, TagName name, PaletteColor color, DateTimeOffset createdAt)
    {
        Id = id;
        Position = position;
        Name = name;
        Color = color;
        CreatedAt = createdAt;
        Version = 1;
    }

    public Guid Id { get; private set; }

    /// <summary>
    /// The project tag's place among the project's tags: they are shown in the order they were
    /// created, and those created with the project share one time.
    /// </summary>
    public int Position { get; private set; }

    public TagName Name { get; private set; } = null!;

    /// <summary>A color of the tag palette (requirements §7.1).</summary>
    public PaletteColor Color { get; private set; }

    /// <summary>When the project tag was created.</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Increases with every change to the name or the color, for conflict detection (ADR 0007).</summary>
    public int Version { get; private set; }

    internal void Rename(TagName name) => Name = name;

    internal void Recolor(PaletteColor color) => Color = color;

    internal void Changed() => Version++;
}

/// <summary>A project tag added when the project is created (requirements §7.1).</summary>
public sealed record NewProjectTag(TagName Name, PaletteColor Color);
