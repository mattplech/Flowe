// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Common.Actors;

/// <summary>
/// How a request reached Flowe, decided only by its credential (requirements §6.10, ADR 0004).
/// <see cref="System"/> belongs to the System actor, which no credential can produce.
/// </summary>
public enum AccessChannel
{
    Browser,
    RestApi,
    Mcp,
    System,
}
