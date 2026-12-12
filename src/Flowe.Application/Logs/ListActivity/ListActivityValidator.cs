// SPDX-License-Identifier: AGPL-3.0-or-later

using FluentValidation;

namespace Flowe.Application.Logs.ListActivity;

internal sealed class ListActivityValidator : AbstractValidator<ListActivity>
{
    /// <summary>The days a range may name: wide enough for any log, narrow enough to stay valid in every time zone.</summary>
    private static readonly DateOnly EarliestDay = new(1970, 1, 1);
    private static readonly DateOnly LatestDay = new(9999, 12, 30);

    public ListActivityValidator()
    {
        RuleFor(request => request.From).Must(day => day is null || IsInRange(day.Value))
            .WithErrorCode("out_of_range").WithMessage($"A day between {EarliestDay:yyyy-MM-dd} and {LatestDay:yyyy-MM-dd}.");
        RuleFor(request => request.To).Must(day => day is null || IsInRange(day.Value))
            .WithErrorCode("out_of_range").WithMessage($"A day between {EarliestDay:yyyy-MM-dd} and {LatestDay:yyyy-MM-dd}.");
        RuleFor(request => request.To).Must((request, to) => request.From is not { } from || to is not { } until || from <= until)
            .WithErrorCode("before_from").WithMessage("The last day can't be before the first.");
        RuleFor(request => request.Group).IsInEnum();
        this.ApplyPagingRules(request => request.Cursor, request => request.Limit);
    }

    private static bool IsInRange(DateOnly day) => day >= EarliestDay && day <= LatestDay;
}
