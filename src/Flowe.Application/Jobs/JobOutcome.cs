// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Jobs;

/// <summary>How a job run ended, for the application log: what it did, or the code of the error it hit.</summary>
public sealed record JobOutcome(bool Succeeded, string Summary);
