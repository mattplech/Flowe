// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Globalization;
using System.Text;

namespace Flowe.Domain.Projects;

/// <summary>
/// Suggests project keys from a project's name (requirements §7.1, architecture: Task numbers and
/// project keys): short keys without diacritics, from the initials of up to four words or the start
/// of a single word, with a number appended until one is free.
/// </summary>
public static class ProjectKeyGenerator
{
    /// <summary>The key of names that yield no valid key, which always gets a number: <c>P1</c>, <c>P2</c>, …</summary>
    public const string GenericBase = "P";

    private const int MaxInitials = 4;
    private const int SingleWordLength = 3;

    /// <summary>
    /// The keys to try, most preferred first: the key from the name, then the same with 1, 2, 3, …
    /// appended, never longer than <see cref="ProjectKey.MaxLength"/>. When those run out, or the
    /// name yields no valid key, generic keys follow. The sequence never ends.
    /// </summary>
    public static IEnumerable<string> Candidates(string? name)
    {
        var baseKey = BaseKey(name);
        if (baseKey is not null)
        {
            yield return baseKey;
            for (var number = 1; baseKey.Length + Digits(number) <= ProjectKey.MaxLength; number++)
            {
                yield return baseKey + number.ToString(CultureInfo.InvariantCulture);
            }
        }

        for (var number = 1; ; number++)
        {
            yield return GenericBase + number.ToString(CultureInfo.InvariantCulture);
        }
    }

    /// <summary>The key a name yields before any number is appended, or nothing when it yields no valid key.</summary>
    public static string? BaseKey(string? name)
    {
        var words = Words(name ?? "");
        var key = words.Count switch
        {
            0 => "",
            1 => words[0][..Math.Min(SingleWordLength, words[0].Length)],
            _ => string.Concat(words.Take(MaxInitials).Select(word => word[0])),
        };
        key = key.ToUpperInvariant();
        return ProjectKey.IsValid(key) ? key : null;
    }

    /// <summary>Runs of ASCII letters and digits, after removing diacritics; everything else separates words.</summary>
    private static List<string> Words(string name)
    {
        var decomposed = name.Normalize(NormalizationForm.FormD);
        var words = new List<string>();
        var word = new StringBuilder();
        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsAsciiLetterOrDigit(character))
            {
                word.Append(character);
            }
            else if (word.Length > 0)
            {
                words.Add(word.ToString());
                word.Clear();
            }
        }

        if (word.Length > 0)
        {
            words.Add(word.ToString());
        }

        return words;
    }

    private static int Digits(int number) => number.ToString(CultureInfo.InvariantCulture).Length;
}
