// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq.Expressions;
using Flowe.Application.Common.Requests;
using FluentValidation;

namespace Flowe.Application.Logs;

/// <summary>The rules of paged log requests: a cursor this server handed out, and a limit within the page sizes.</summary>
internal static class PagingRules
{
    public static void ApplyPagingRules<T>(
        this AbstractValidator<T> validator,
        Expression<Func<T, string?>> cursor,
        Expression<Func<T, int?>> limit)
    {
        validator.RuleFor(cursor).Must(value => value is null || ActivityCursor.TryParse(value) is not null)
            .WithErrorCode("invalid").WithMessage("Not a cursor from a previous page.");
        validator.RuleFor(limit).Must(value => value is null or >= 1 and <= Paging.MaxLimit)
            .WithErrorCode("out_of_range").WithMessage($"Between 1 and {Paging.MaxLimit}.");
    }
}
