// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Common.Results;

/// <summary>The result of a command that returns nothing but success or an error.</summary>
public readonly record struct Unit
{
    public static Unit Value => default;
}
