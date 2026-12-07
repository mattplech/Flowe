// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Common;

namespace Flowe.Domain.Projects;

/// <summary>A project's name: required, single-line, and not unique (requirements §7.1).</summary>
public sealed record ProjectName
{
    public const int MinLength = 1;
    public const int MaxLength = 100;

    private ProjectName(string value) => Value = value;

    public string Value { get; }

    public static DomainError? Check(string? value)
    {
        var normalized = Text.Normalize(value ?? "");
        return Text.CheckLength(normalized, MinLength, MaxLength) ?? Text.CheckSingleLine(normalized);
    }

    /// <summary>Creates a project name from a value that has passed <see cref="Check"/>.</summary>
    public static ProjectName Create(string value) =>
        Check(value) is { } error
            ? throw new ArgumentException($"Not a valid project name: {error.Message}", nameof(value))
            : new ProjectName(Text.Normalize(value));

    public override string ToString() => Value;
}
