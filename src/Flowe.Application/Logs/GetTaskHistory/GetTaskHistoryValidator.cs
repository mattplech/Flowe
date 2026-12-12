// SPDX-License-Identifier: AGPL-3.0-or-later

using FluentValidation;

namespace Flowe.Application.Logs.GetTaskHistory;

internal sealed class GetTaskHistoryValidator : AbstractValidator<GetTaskHistory>
{
    public GetTaskHistoryValidator() => this.ApplyPagingRules(request => request.Cursor, request => request.Limit);
}
