// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Text;

namespace Flowe.Domain.Ordering;

/// <summary>
/// A position in a manual order (requirements §8.4, ADR 0008): a short base-62 string, compared
/// byte by byte, between any two of which another can always be generated, so a move changes only
/// the moved item. The algorithm is the one of the <c>fractional-indexing</c> package; both test
/// suites check it against the shared vectors in <c>tests/shared/order-keys.json</c>.
/// </summary>
public sealed record OrderKey : IComparable<OrderKey>
{
    /// <summary>A longer key makes its column be rebalanced (architecture: Ordering algorithm).</summary>
    public const int MaxLength = 64;

    /// <summary>The longest key storage accepts: a key over the limit exists only until its column is rebalanced.</summary>
    public const int StorageMaxLength = 2 * MaxLength;

    private const string Digits = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";
    private const char Zero = '0';
    private const char Last = 'z';
    private static readonly string SmallestInteger = "A" + new string(Zero, 26);

    private OrderKey(string value) => Value = value;

    public string Value { get; }

    public static bool IsValid(string? value) => value is not null && Validate(value) is null;

    /// <summary>A key from storage or from a request, which must be a valid key.</summary>
    /// <exception cref="FormatException">The value isn't a valid key.</exception>
    public static OrderKey Parse(string value) =>
        Validate(value) is { } problem ? throw new FormatException(problem) : new OrderKey(value);

    /// <summary>
    /// A key between two others; either may be missing, for the start or the end of the order. Two
    /// given the wrong way round are swapped.
    /// </summary>
    /// <exception cref="ArgumentException">The two keys are the same.</exception>
    public static OrderKey Between(OrderKey? before, OrderKey? after) =>
        new(KeyBetween(before?.Value, after?.Value));

    /// <summary><paramref name="count"/> keys in ascending order between two others, spread evenly.</summary>
    public static IReadOnlyList<OrderKey> ManyBetween(OrderKey? before, OrderKey? after, int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        return [.. KeysBetween(before?.Value, after?.Value, count).Select(key => new OrderKey(key))];
    }

    public static bool operator <(OrderKey left, OrderKey right) => left.CompareTo(right) < 0;

    public static bool operator <=(OrderKey left, OrderKey right) => left.CompareTo(right) <= 0;

    public static bool operator >(OrderKey left, OrderKey right) => left.CompareTo(right) > 0;

    public static bool operator >=(OrderKey left, OrderKey right) => left.CompareTo(right) >= 0;

    /// <summary>Byte-wise, as the database's <c>COLLATE "C"</c> and JavaScript compare (architecture: Ordering algorithm).</summary>
    public int CompareTo(OrderKey? other) => string.CompareOrdinal(Value, other?.Value);

    public override string ToString() => Value;

    private static string KeyBetween(string? a, string? b)
    {
        if (a is not null)
        {
            ThrowIfInvalid(a);
        }

        if (b is not null)
        {
            ThrowIfInvalid(b);
        }

        // Neighbours given the wrong way round are swapped, as the reference implementation does.
        if (a is not null && b is not null && string.CompareOrdinal(a, b) > 0)
        {
            (a, b) = (b, a);
        }

        if (a is not null && b is not null && a == b)
        {
            throw new ArgumentException($"No key lies between {a} and itself.");
        }

        if (a is null)
        {
            return b is null ? "a" + Zero : KeyBefore(b);
        }

        var integerA = IntegerPart(a);
        var fractionA = a[integerA.Length..];
        if (b is null)
        {
            return IncrementInteger(integerA) ?? integerA + Midpoint(fractionA, null);
        }

        var integerB = IntegerPart(b);
        if (integerA == integerB)
        {
            return integerA + Midpoint(fractionA, b[integerB.Length..]);
        }

        var incremented = IncrementInteger(integerA) ?? throw new ArgumentException($"No key comes after {a}.");
        return string.CompareOrdinal(incremented, b) < 0 ? incremented : integerA + Midpoint(fractionA, null);
    }

    private static List<string> KeysBetween(string? a, string? b, int count)
    {
        if (count == 0)
        {
            return [];
        }

        if (count == 1)
        {
            return [KeyBetween(a, b)];
        }

        if (b is null)
        {
            var keys = new List<string> { KeyBetween(a, b) };
            while (keys.Count < count)
            {
                keys.Add(KeyBetween(keys[^1], b));
            }

            return keys;
        }

        if (a is null)
        {
            var keys = new List<string> { KeyBetween(a, b) };
            while (keys.Count < count)
            {
                keys.Add(KeyBetween(a, keys[^1]));
            }

            keys.Reverse();
            return keys;
        }

        var middle = count / 2;
        var key = KeyBetween(a, b);
        return [.. KeysBetween(a, key, middle), key, .. KeysBetween(key, b, count - middle - 1)];
    }

    private static string KeyBefore(string b)
    {
        var integerB = IntegerPart(b);
        if (integerB == SmallestInteger)
        {
            return integerB + Midpoint("", b[integerB.Length..]);
        }

        if (string.CompareOrdinal(integerB, b) < 0)
        {
            return integerB;
        }

        return DecrementInteger(integerB) ?? throw new ArgumentException($"No key comes before {b}.");
    }

    private static string Midpoint(string a, string? b)
    {
        if (b is not null && string.CompareOrdinal(a, b) >= 0)
        {
            throw new ArgumentException($"{a} doesn't come before {b}.");
        }

        if ((a.Length > 0 && a[^1] == Zero) || (b is { Length: > 0 } && b[^1] == Zero))
        {
            throw new ArgumentException("A key's fraction never ends in zero.");
        }

        if (b is not null)
        {
            var shared = 0;
            while (shared < b.Length && (shared < a.Length ? a[shared] : Zero) == b[shared])
            {
                shared++;
            }

            if (shared > 0)
            {
                return b[..shared] + Midpoint(a.Length > shared ? a[shared..] : "", b[shared..]);
            }
        }

        var digitA = a.Length > 0 ? Digits.IndexOf(a[0], StringComparison.Ordinal) : 0;
        var digitB = b is not null ? Digits.IndexOf(b[0], StringComparison.Ordinal) : Digits.Length;
        if (digitB - digitA > 1)
        {
            // JavaScript's Math.round rounds halves up, as AwayFromZero does for positive numbers.
            return Digits[(int)Math.Round(0.5 * (digitA + digitB), MidpointRounding.AwayFromZero)].ToString();
        }

        return b is { Length: > 1 }
            ? b[..1]
            : Digits[digitA] + Midpoint(a.Length > 1 ? a[1..] : "", null);
    }

    private static int IntegerLength(char head) => head switch
    {
        >= 'a' and <= 'z' => head - 'a' + 2,
        >= 'A' and <= 'Z' => 'Z' - head + 2,
        _ => throw new ArgumentException($"{head} can't start a key."),
    };

    private static string IntegerPart(string key)
    {
        var length = IntegerLength(key[0]);
        return length <= key.Length ? key[..length] : throw new ArgumentException($"{key} is too short for its head.");
    }

    private static string? IncrementInteger(string integer)
    {
        var head = integer[0];
        var trailing = new StringBuilder();
        for (var i = integer.Length - 1; i >= 1; i--)
        {
            var digit = Digits.IndexOf(integer[i], StringComparison.Ordinal) + 1;
            if (digit < Digits.Length)
            {
                return head + integer[1..i] + Digits[digit] + trailing;
            }

            trailing.Insert(0, Zero);
        }

        switch (head)
        {
            case 'Z':
                return "a" + Zero;
            case 'z':
                return null;
        }

        var next = (char)(head + 1);
        var rest = trailing.ToString();
        return next > 'a' ? next + rest + Zero : next + rest[1..];
    }

    private static string? DecrementInteger(string integer)
    {
        var head = integer[0];
        var trailing = new StringBuilder();
        for (var i = integer.Length - 1; i >= 1; i--)
        {
            var digit = Digits.IndexOf(integer[i], StringComparison.Ordinal) - 1;
            if (digit >= 0)
            {
                return head + integer[1..i] + Digits[digit] + trailing;
            }

            trailing.Insert(0, Last);
        }

        switch (head)
        {
            case 'a':
                return "Z" + Last;
            case 'A':
                return null;
        }

        var previous = (char)(head - 1);
        var rest = trailing.ToString();
        return previous < 'Z' ? previous + rest + Last : previous + rest[1..];
    }

    private static void ThrowIfInvalid(string key)
    {
        if (Validate(key) is { } problem)
        {
            throw new ArgumentException(problem);
        }
    }

    private static string? Validate(string key)
    {
        if (key.Length == 0 || key.Length > StorageMaxLength || !key.All(char.IsAsciiLetterOrDigit))
        {
            return $"{key} isn't a base-62 key.";
        }

        if (key == SmallestInteger)
        {
            return $"{key} is reserved.";
        }

        if (!char.IsAsciiLetter(key[0]) || IntegerLength(key[0]) > key.Length)
        {
            return $"{key} has no valid integer part.";
        }

        return key.Length > IntegerLength(key[0]) && key[^1] == Zero ? $"{key} ends in zero." : null;
    }
}
