// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Domain.Projects;

/// <summary>
/// A project role: a name, a rank and a set of permissions, stored as a row (ADR 0003). The four
/// built-in roles have fixed IDs and belong to no project; custom roles (requirements §7.5) will be
/// rows of their project, so they need no new authorization code.
/// </summary>
public sealed class ProjectRole
{
    /// <summary>For EF Core, which sets the properties itself.</summary>
    private ProjectRole()
    {
    }

    private ProjectRole(Guid id, string name, int rank, ProjectPermission[] permissions)
    {
        Id = id;
        Name = name;
        Rank = rank;
        Permissions = permissions;
    }

    /// <summary>Every permission; the only role with ManageProject (requirements §7.2).</summary>
    public static ProjectRole Owner { get; } = new(
        new Guid("0193a0c0-0000-7000-8000-000000000004"),
        "Owner",
        4,
        Enum.GetValues<ProjectPermission>());

    public static ProjectRole Admin { get; } = new(
        new Guid("0193a0c0-0000-7000-8000-000000000003"),
        "Admin",
        3,
        [.. Enum.GetValues<ProjectPermission>().Where(permission => permission != ProjectPermission.ManageProject)]);

    public static ProjectRole Member { get; } = new(
        new Guid("0193a0c0-0000-7000-8000-000000000002"),
        "Member",
        2,
        [
            ProjectPermission.View,
            ProjectPermission.CreateTask,
            ProjectPermission.UpdateTask,
            ProjectPermission.DeleteTask,
            ProjectPermission.ManageTags,
        ]);

    public static ProjectRole Viewer { get; } = new(
        new Guid("0193a0c0-0000-7000-8000-000000000001"),
        "Viewer",
        1,
        [ProjectPermission.View]);

    /// <summary>Owner &gt; Admin &gt; Member &gt; Viewer (requirements §7.3).</summary>
    public static IReadOnlyList<ProjectRole> BuiltIn { get; } = [Owner, Admin, Member, Viewer];

    public Guid Id { get; private set; }

    public string Name { get; private set; } = "";

    /// <summary>Higher ranks outrank lower ones (requirements §7.3).</summary>
    public int Rank { get; private set; }

    public ProjectPermission[] Permissions { get; private set; } = [];

    public bool Has(ProjectPermission permission) => Permissions.Contains(permission);

    /// <summary>A built-in role by its ID. Custom roles (requirements §7.5) will be looked up in their project.</summary>
    public static ProjectRole ById(Guid id) =>
        BuiltIn.FirstOrDefault(role => role.Id == id)
            ?? throw new ArgumentException($"There is no built-in project role {id}.", nameof(id));

    /// <summary>
    /// Whether a member of this role may be assigned to tasks: only roles that may edit tasks
    /// (requirements §8.3), so Viewers can't be.
    /// </summary>
    public bool CanBeAssigned => Has(ProjectPermission.UpdateTask);
}
