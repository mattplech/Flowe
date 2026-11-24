// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Setup;
using Flowe.Application.Tests.Fakes;

namespace Flowe.Application.Tests.Setup;

public sealed class SetupModeTests
{
    private readonly SetupMode _setupMode = new(new FakeSecrets());

    [Fact]
    public void Is_inactive_until_entered() => _setupMode.IsActive.ShouldBeFalse();

    [Theory]
    [InlineData(FakeSecrets.SetupCode)]
    [InlineData("k7qd-m2xw-9fhr")]
    [InlineData("K7QDM2XW9FHR")]
    [InlineData(" K7QD M2XW 9FHR ")]
    public void Accepts_the_code_however_it_is_typed(string typed)
    {
        _setupMode.Enter();

        _setupMode.Accepts(typed).ShouldBeTrue();
    }

    [Fact]
    public void Refuses_any_other_code()
    {
        _setupMode.Enter();

        _setupMode.Accepts("K7QD-M2XW-9FHS").ShouldBeFalse();
    }

    [Fact]
    public void Accepts_no_code_once_left()
    {
        _setupMode.Enter();
        _setupMode.Leave();

        _setupMode.IsActive.ShouldBeFalse();
        _setupMode.Accepts(FakeSecrets.SetupCode).ShouldBeFalse();
    }
}
