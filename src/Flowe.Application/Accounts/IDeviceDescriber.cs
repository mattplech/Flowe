// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Accounts;

/// <summary>Turns a user agent into a description people recognise, such as "Firefox on Windows" (requirements §6.4).</summary>
public interface IDeviceDescriber
{
    string Describe(string? userAgent);
}
