// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Domain.Common;

/// <summary>
/// An expected rule violation (architecture: Layer responsibilities). Rules about one field, such
/// as a username's length, use short codes like <c>too_long</c>; rules about a whole operation use
/// dotted codes like <c>setup.already_completed</c>, which the Application layer's error catalog lists.
/// </summary>
public sealed record DomainError(string Code, string Message);
