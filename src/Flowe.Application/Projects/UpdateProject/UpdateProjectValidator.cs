// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Validation;
using Flowe.Domain.Common;
using Flowe.Domain.Projects;
using FluentValidation;

namespace Flowe.Application.Projects.UpdateProject;

/// <summary>Fields are reported by their names in the request body, the changes.</summary>
internal sealed class UpdateProjectValidator : AbstractValidator<UpdateProject>
{
    public UpdateProjectValidator()
    {
        RuleFor(request => request.Changes.Name)
            .Configure(rule => rule.PropertyName = nameof(ProjectChanges.Name))
            .Satisfies(name => name is null ? null : ProjectName.Check(name));
        RuleFor(request => request.Changes.Description)
            .Configure(rule => rule.PropertyName = nameof(ProjectChanges.Description))
            .Satisfies(description => MarkdownText.Check(description, Project.DescriptionMaxLength));
        RuleFor(request => request.Changes.Color).IsInEnum().OverridePropertyName(nameof(ProjectChanges.Color));
        RuleFor(request => request.Changes.Version)
            .GreaterThan(0)
            .WithErrorCode("out_of_range")
            .WithMessage("A version is 1 or more.")
            .OverridePropertyName(nameof(ProjectChanges.Version));
    }
}
