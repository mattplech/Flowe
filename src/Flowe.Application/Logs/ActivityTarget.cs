// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Logs;

/// <summary>What an activity entry is about, with a snapshot of its label, such as <c>WEB-42</c>.</summary>
public sealed record ActivityTarget(string Type, Guid Id, string Label);

/// <summary>The task whose history an entry belongs to, with a snapshot of its title.</summary>
public sealed record ActivityTask(Guid Id, string Title);
