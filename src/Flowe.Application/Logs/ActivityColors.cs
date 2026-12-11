// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Text.Json;
using Flowe.Application.Common.Contracts;
using Flowe.Domain.Common;

namespace Flowe.Application.Logs;

/// <summary>Colors in activity entries.</summary>
internal static class ActivityColors
{
    /// <summary>The color as the API names it, so the log reads like the API.</summary>
    public static string NameOf(PaletteColor color) => JsonNamingPolicy.CamelCase.ConvertName(color.ToContract().ToString());
}
