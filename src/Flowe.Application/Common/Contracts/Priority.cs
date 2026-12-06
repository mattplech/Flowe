// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Tasks;

namespace Flowe.Application.Common.Contracts;

/// <summary>
/// A task's priority (requirements §8.3), as requests and results name it. It mirrors Domain's
/// levels, which presentation code can't see (ADR 0001).
/// </summary>
public enum Priority
{
    Low,
    Normal,
    High,
    Critical,
}

/// <summary>Converts between the contract's priorities and Domain's, which have the same members.</summary>
public static class PriorityMapping
{
    public static TaskPriority ToDomain(this Priority priority) => Enum.Parse<TaskPriority>(priority.ToString());

    public static Priority ToContract(this TaskPriority priority) => Enum.Parse<Priority>(priority.ToString());
}
