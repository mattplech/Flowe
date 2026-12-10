// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Common.Work;

/// <summary>Expensive work whose concurrency is capped (architecture: Rate limiting, Expensive work).</summary>
public enum WorkKind
{
    PasswordHashing,

    /// <summary>Decoding and re-encoding uploaded images, which needs up to about 250 MB each (ADR 0019).</summary>
    ImageProcessing,
}
