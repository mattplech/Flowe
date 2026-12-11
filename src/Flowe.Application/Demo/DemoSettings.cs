// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Demo;

/// <summary>Whether demo mode is on (<c>FLOWE_DEMO</c>, requirements §4.6), set by the operator in the server configuration.</summary>
public sealed record DemoSettings(bool Enabled);
