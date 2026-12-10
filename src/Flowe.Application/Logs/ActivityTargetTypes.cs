// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Logs;

/// <summary>What activity entries are about: stable codes, stored with every entry.</summary>
public static class ActivityTargetTypes
{
    public const string Project = "project";

    public const string Column = "column";

    public const string Task = "task";

    /// <summary>A person: a member, or someone invited; the label is their username.</summary>
    public const string Member = "member";
}
