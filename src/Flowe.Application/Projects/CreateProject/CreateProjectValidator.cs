// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Validation;
using Flowe.Domain.Common;
using Flowe.Domain.Projects;
using Flowe.Domain.Tags;
using FluentValidation;

namespace Flowe.Application.Projects.CreateProject;

internal sealed class CreateProjectValidator : AbstractValidator<CreateProject>
{
    public CreateProjectValidator()
    {
        RuleFor(request => request.Name).Satisfies(ProjectName.Check);
        RuleFor(request => request.Key).Satisfies(key => key is null ? null : ProjectKey.Check(key));
        RuleFor(request => request.Description)
            .Satisfies(description => MarkdownText.Check(description, Project.DescriptionMaxLength));
        RuleFor(request => request.Color).IsInEnum();
        RuleFor(request => request.Tags)
            .Must(tags => tags is null || tags.Count <= Project.MaxTags)
            .WithErrorCode("too_many")
            .WithMessage($"At most {Project.MaxTags} project tags.");
        RuleForEach(request => request.Tags).ChildRules(tag =>
        {
            tag.RuleFor(input => input.Name).Satisfies(TagName.Check);
            tag.RuleFor(input => input.Color).IsInEnum();
        });
    }
}
