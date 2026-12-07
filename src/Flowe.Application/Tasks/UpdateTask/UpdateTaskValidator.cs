// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Validation;
using Flowe.Domain.Common;
using Flowe.Domain.Tasks;
using FluentValidation;

namespace Flowe.Application.Tasks.UpdateTask;

/// <summary>Fields are reported by their names in the request body, the changes.</summary>
internal sealed class UpdateTaskValidator : AbstractValidator<UpdateTask>
{
    public UpdateTaskValidator()
    {
        RuleFor(request => request.Changes.Title)
            .Configure(rule => rule.PropertyName = nameof(TaskChanges.Title))
            .Satisfies(title => title is null ? null : TaskTitle.Check(title));
        RuleFor(request => request.Changes.Description)
            .Configure(rule => rule.PropertyName = nameof(TaskChanges.Description))
            .Satisfies(description => description is null ? null : MarkdownText.Check(description, TaskItem.DescriptionMaxLength));
        RuleFor(request => request.Changes.Priority).IsInEnum().OverridePropertyName(nameof(TaskChanges.Priority));
        RuleFor(request => request.Changes.Version)
            .GreaterThan(0)
            .WithErrorCode("out_of_range")
            .WithMessage("A version is 1 or more.")
            .OverridePropertyName(nameof(TaskChanges.Version));
    }
}
