// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Domain.Tasks;

/// <summary>A task's priority (requirements §8.3), from the lowest to the highest; new tasks are Normal.</summary>
public enum TaskPriority
{
    Low,
    Normal,
    High,
    Critical,
}
