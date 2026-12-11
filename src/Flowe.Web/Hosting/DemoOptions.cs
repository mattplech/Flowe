// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Web.Hosting;

/// <summary>Demo mode (requirements §4.6, architecture: Configuration).</summary>
internal sealed class DemoOptions
{
    /// <summary><c>true</c> starts the app with sample data; <c>false</c>, the default, doesn't.</summary>
    [ConfigurationKeyName("FLOWE_DEMO")]
    public bool Enabled { get; init; }
}
