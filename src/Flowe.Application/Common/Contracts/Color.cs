// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Common;

namespace Flowe.Application.Common.Contracts;

/// <summary>
/// A color of the tag palette (requirements §8.6), as requests and results name it. It mirrors
/// Domain's palette, which presentation code can't see (ADR 0001).
/// </summary>
public enum Color
{
    Blue,
    Violet,
    Teal,
    Green,
    Amber,
    Rose,
    Slate,
}

/// <summary>Converts between the contract's colors and Domain's palette, which have the same members.</summary>
public static class ColorMapping
{
    public static PaletteColor ToDomain(this Color color) => Enum.Parse<PaletteColor>(color.ToString());

    public static Color ToContract(this PaletteColor color) => Enum.Parse<Color>(color.ToString());
}
