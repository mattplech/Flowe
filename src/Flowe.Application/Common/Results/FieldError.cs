// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Common.Results;

/// <summary>One rule a field broke, e.g. <c>too_long</c> with "At most 32 characters.".</summary>
public sealed record FieldError(string Code, string Message);
