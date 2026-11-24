// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Common.Work;

/// <summary>Expensive work whose concurrency is capped (architecture: Rate limiting, Expensive work).</summary>
public enum WorkKind
{
    PasswordHashing,
}
