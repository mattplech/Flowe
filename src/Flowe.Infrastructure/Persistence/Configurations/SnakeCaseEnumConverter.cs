// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Text.Json;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Flowe.Infrastructure.Persistence.Configurations;

/// <summary>
/// Stores an enum as its snake_case name, e.g. <c>super_admin</c>: readable in the database, and
/// safe when members are added or reordered.
/// </summary>
internal sealed class SnakeCaseEnumConverter<TEnum>() : ValueConverter<TEnum, string>(
    value => ToCode(value),
    code => FromCode(code))
    where TEnum : struct, Enum
{
    public const int MaxLength = 32;

    private static readonly Dictionary<string, TEnum> ByCode =
        Enum.GetValues<TEnum>().ToDictionary(ToCode, value => value, StringComparer.Ordinal);

    private static string ToCode(TEnum value) => JsonNamingPolicy.SnakeCaseLower.ConvertName(value.ToString());

    private static TEnum FromCode(string code) =>
        ByCode.TryGetValue(code, out var value)
            ? value
            : throw new InvalidOperationException($"{code} isn't a {typeof(TEnum).Name}.");
}
