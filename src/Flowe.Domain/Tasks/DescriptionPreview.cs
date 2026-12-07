// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Text;
using System.Text.RegularExpressions;

namespace Flowe.Domain.Tasks;

/// <summary>
/// The short plain-text preview of a task's description that its card shows (requirements §8.3):
/// the Markdown formatting removed, whitespace collapsed, and cut at a word boundary. It is kept
/// on the task row, so the board reads one table (architecture: Persistence).
/// </summary>
public static partial class DescriptionPreview
{
    public const int MaxLength = 200;

    private const string Ellipsis = "…";

    public static string From(string markdown)
    {
        var text = new StringBuilder();
        var inFence = false;
        foreach (var rawLine in markdown.ReplaceLineEndings("\n").Split('\n'))
        {
            var line = rawLine.Trim();
            if (FenceLine().IsMatch(line))
            {
                inFence = !inFence;
                continue;
            }

            if (!inFence)
            {
                line = BlockMarker().Replace(line, "");
                if (HorizontalRule().IsMatch(line))
                {
                    continue;
                }
            }

            text.Append(Inline(line)).Append(' ');
        }

        return Shorten(Whitespace().Replace(text.ToString(), " ").Trim());
    }

    /// <summary>Removes inline formatting: images and links keep their text, emphasis and code their content.</summary>
    private static string Inline(string line)
    {
        line = Image().Replace(line, "$1");
        line = Link().Replace(line, "$1");
        line = Autolink().Replace(line, "$1");
        line = HtmlTag().Replace(line, "");
        line = Emphasis().Replace(line, "");
        return line;
    }

    /// <summary>At most <see cref="MaxLength"/> characters, cut after the last whole word, with an ellipsis.</summary>
    private static string Shorten(string text)
    {
        var runes = text.EnumerateRunes().ToArray();
        if (runes.Length <= MaxLength)
        {
            return text;
        }

        var kept = string.Concat(runes.Take(MaxLength - 1).Select(rune => rune.ToString()));
        var lastSpace = kept.LastIndexOf(' ');
        if (lastSpace > 0)
        {
            kept = kept[..lastSpace];
        }

        return kept.TrimEnd(' ', ',', ';', ':', '.', '-') + Ellipsis;
    }

    [GeneratedRegex(@"^(```|~~~)")]
    private static partial Regex FenceLine();

    /// <summary>Headings, block quotes, list markers and task-list boxes at the start of a line.</summary>
    [GeneratedRegex(@"^((#{1,6}|>+)\s*)?(([-*+]|\d+[.)])\s+)?(\[[ xX]\]\s+)?")]
    private static partial Regex BlockMarker();

    [GeneratedRegex(@"^([-*_]\s*){3,}$")]
    private static partial Regex HorizontalRule();

    [GeneratedRegex(@"!\[([^\]]*)\]\([^)]*\)")]
    private static partial Regex Image();

    [GeneratedRegex(@"\[([^\]]*)\]\([^)]*\)")]
    private static partial Regex Link();

    [GeneratedRegex(@"<((?:https?|mailto):[^>\s]+)>")]
    private static partial Regex Autolink();

    [GeneratedRegex(@"</?[A-Za-z][^>]*>")]
    private static partial Regex HtmlTag();

    /// <summary>Emphasis, strikethrough and code markers; underscores only around words, not inside them.</summary>
    [GeneratedRegex(@"\*{1,3}|~~|`+|(?<![\p{L}\p{N}])_{1,3}|_{1,3}(?![\p{L}\p{N}])")]
    private static partial Regex Emphasis();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
