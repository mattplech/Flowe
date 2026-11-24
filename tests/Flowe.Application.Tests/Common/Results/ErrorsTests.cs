// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Results;
using Flowe.Domain.Common;
using Flowe.Domain.Settings;

namespace Flowe.Application.Tests.Common.Results;

public sealed class ErrorsTests
{
    [Fact]
    public void Codes_are_unique() => Errors.All.Select(error => error.Code).ShouldBeUnique();

    [Fact]
    public void Codes_are_dotted_and_lower_case() =>
        Errors.All.ShouldAllBe(error => System.Text.RegularExpressions.Regex.IsMatch(error.Code, "^[a-z_]+(\\.[a-z_]+)+$"));

    [Fact]
    public void A_domain_error_gets_the_kind_the_catalog_gives_its_code()
    {
        var error = Errors.FromDomain(SystemSettings.SetupAlreadyCompleted);

        error.Code.ShouldBe("setup.already_completed");
        error.Kind.ShouldBe(ErrorKind.Conflict);
    }

    [Fact]
    public void A_domain_error_outside_the_catalog_is_a_bug() =>
        Should.Throw<InvalidOperationException>(() => Errors.FromDomain(new DomainError("task.unknown_rule", "No such rule.")));
}
