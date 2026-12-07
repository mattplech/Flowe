// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Common;

namespace Flowe.Domain.Projects;

/// <summary>
/// A project: its fields and its members (requirements §7.1, §7.4). Its columns and tasks are
/// aggregates of their own, so work on the board never locks the project (ADR 0007). Every project
/// has exactly one Owner.
/// </summary>
public sealed class Project : AggregateRoot
{
    public const int DescriptionMaxLength = 20_000;

    private readonly List<ProjectMember> _members = [];

    /// <summary>For EF Core, which sets the properties itself.</summary>
    private Project()
    {
    }

    public Guid Id { get; private set; }

    /// <summary>Set when the project is created and never changed (requirements §7.1).</summary>
    public ProjectKey Key { get; private set; } = null!;

    public ProjectName Name { get; private set; } = null!;

    public MarkdownText Description { get; private set; } = MarkdownText.Empty;

    public PaletteColor Color { get; private set; }

    public Guid CreatedBy { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Increases with every change to the name or description, for conflict detection (ADR 0007).</summary>
    public int Version { get; private set; }

    /// <summary>Increases with every change, for ordering live updates (ADR 0007).</summary>
    public long Revision { get; private set; }

    public IReadOnlyList<ProjectMember> Members => _members;

    /// <summary>A new project, whose creator becomes its Owner (requirements §7.1).</summary>
    public static Project Create(
        Guid id,
        ProjectKey key,
        ProjectName name,
        MarkdownText description,
        PaletteColor color,
        Guid creatorId,
        DateTimeOffset now)
    {
        var project = new Project
        {
            Id = id,
            Key = key,
            Name = name,
            Description = description,
            Color = color,
            CreatedBy = creatorId,
            CreatedAt = now,
            Version = 1,
            Revision = 1,
        };
        project._members.Add(new ProjectMember(creatorId, ProjectRole.Owner.Id, now));
        project.Raise(new ProjectCreated(id, key.Value, name.Value));
        return project;
    }
}
