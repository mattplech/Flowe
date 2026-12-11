// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Validation;
using Flowe.Domain.Common;
using Flowe.Domain.Tasks;
using FluentValidation;

namespace Flowe.Application.Tasks.CreateTask;

/// <summary>Fields are reported by their names in the request body, the new task.</summary>
internal sealed class CreateTaskValidator : AbstractValidator<CreateTask>
{
    public CreateTaskValidator()
    {
        RuleFor(request => request.Task.Title)
            .Configure(rule => rule.PropertyName = nameof(NewTask.Title))
            .Satisfies(TaskTitle.Check);
        RuleFor(request => request.Task.Description)
            .Configure(rule => rule.PropertyName = nameof(NewTask.Description))
            .Satisfies(description => MarkdownText.Check(description, TaskItem.DescriptionMaxLength));
        RuleFor(request => request.Task.Priority).IsInEnum().OverridePropertyName(nameof(NewTask.Priority));
        RuleFor(request => request.Task.Assignees)
            .Must(assignees => assignees is null || assignees.Distinct().Count() <= TaskItem.MaxAssignees)
            .WithErrorCode("too_many")
            .WithMessage($"At most {TaskItem.MaxAssignees} assignees.")
            .OverridePropertyName(nameof(NewTask.Assignees));
        RuleFor(request => request.Task.Tags)
            .Must(tags => tags is null || tags.Distinct().Count() <= TaskItem.MaxTags)
            .WithErrorCode("too_many")
            .WithMessage($"At most {TaskItem.MaxTags} tags.")
            .OverridePropertyName(nameof(NewTask.Tags));
    }
}
