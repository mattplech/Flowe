// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Globalization;
using Flowe.Domain.Projects;

namespace Flowe.Domain.Tasks;

/// <summary>
/// A task's human identifier: its project key and its number, such as <c>WEB-42</c> (requirements
/// §8.3). Assigned at creation and never changed; numbers are never reused, so keys aren't either.
/// </summary>
public sealed record TaskKey
{
    private TaskKey(ProjectKey project, long number)
    {
        Project = project;
        Number = number;
    }

    public ProjectKey Project { get; }

    public long Number { get; }

    public string Value => string.Create(CultureInfo.InvariantCulture, $"{Project.Value}-{Number}");

    public static TaskKey Of(ProjectKey project, long number) =>
        number < 1
            ? throw new ArgumentOutOfRangeException(nameof(number), number, "Task numbers start at 1.")
            : new TaskKey(project, number);

    /// <summary>
    /// Reads a task key as people type it, in any letter case, such as <c>web-42</c>. Anything
    /// else, including a number with leading zeros or a sign, isn't a task key.
    /// </summary>
    public static TaskKey? TryParse(string? value)
    {
        var text = (value ?? "").Trim();
        var hyphen = text.LastIndexOf('-');
        if (hyphen <= 0 || hyphen == text.Length - 1)
        {
            return null;
        }

        var digits = text[(hyphen + 1)..];
        if (digits[0] == '0'
            || !digits.All(char.IsAsciiDigit)
            || !long.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var number)
            || !ProjectKey.IsValid(text[..hyphen]))
        {
            return null;
        }

        return new TaskKey(ProjectKey.Create(text[..hyphen]), number);
    }

    public override string ToString() => Value;
}
