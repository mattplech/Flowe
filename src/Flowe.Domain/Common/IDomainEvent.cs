// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Domain.Common;

/// <summary>
/// A fact that has already happened and can't be refused, named in the past tense (ADR 0006).
/// Events carry identifiers and old and new values; the log writers look up what else they need.
/// </summary>
public interface IDomainEvent;
