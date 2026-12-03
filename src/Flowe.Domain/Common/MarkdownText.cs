// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Domain.Common;

/// <summary>
/// Optional Markdown, such as a project's or a task's description: several lines, trimmed and
/// normalized like every text field, and empty when there is none (architecture: Domain model, Limits).
/// </summary>
public sealed record MarkdownText
{
    private MarkdownText(string value) => Value = value;

    public static MarkdownText Empty { get; } = new("");

    public string Value { get; }

    public bool IsEmpty => Value.Length == 0;

    public static DomainError? Check(string? value, int maxLength)
    {
        var normalized = Text.Normalize(value ?? "");
        if (Text.CheckWellFormed(normalized) is { } error)
        {
            return error;
        }

        return Text.Length(normalized) > maxLength ? FieldErrors.TooLong(maxLength) : null;
    }

    /// <summary>Creates Markdown text from a value that has passed <see cref="Check"/>.</summary>
    public static MarkdownText Create(string? value, int maxLength) =>
        Check(value, maxLength) is { } error
            ? throw new ArgumentException($"Not valid Markdown text: {error.Message}", nameof(value))
            : new MarkdownText(Text.Normalize(value ?? ""));

    public override string ToString() => Value;
}
