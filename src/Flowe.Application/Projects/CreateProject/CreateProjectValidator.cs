// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Validation;
using Flowe.Domain.Common;
using Flowe.Domain.Projects;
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
    }
}
