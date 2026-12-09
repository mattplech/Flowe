// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Users;

namespace Flowe.Domain.Tests.Users;

public sealed class UserTests
{
    [Fact]
    public void A_registered_user_has_the_User_role_and_no_system_permissions()
    {
        var user = TestData.RegisteredUser();

        user.SystemRole.ShouldBe(SystemRole.User);
        user.SystemPermissions.ShouldBeEmpty();
        user.CanSignIn.ShouldBeTrue();
        user.PullEvents().ShouldBe([new UserRegistered(user.Id, InviteLinkId: null)]);
    }

    [Fact]
    public void The_first_Super_Admin_has_every_system_permission() =>
        TestData.SuperAdmin().SystemPermissions.Order().ShouldBe(Enum.GetValues<SystemPermission>().Order());
}
