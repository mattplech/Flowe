// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Invites;
using Flowe.Domain.Users;

namespace Flowe.Domain.Tests.Invites;

/// <summary>Requirements §6.3: single-use links that expire, created only with ManageInvites.</summary>
public sealed class InviteLinkTests
{
    private readonly User _admin = TestData.SuperAdmin();

    [Fact]
    public void A_new_link_expires_after_the_chosen_number_of_days()
    {
        var link = Create(InviteLinkExpiry.Create(3));

        link.CreatedByUserId.ShouldBe(_admin.Id);
        link.ExpiresAt.ShouldBe(TestData.Now.AddDays(3));
        link.PullEvents().ShouldBe([new InviteLinkCreated(link.Id, _admin.Id, TestData.Now.AddDays(3))]);
    }

    [Fact]
    public void Only_a_user_with_ManageInvites_creates_links() =>
        Should.Throw<ArgumentException>(() => InviteLink.Create(
            Guid.NewGuid(), TestData.RegisteredUser(), "hash", InviteLinkExpiry.Default, TestData.Now));

    [Fact]
    public void Is_usable_until_it_expires()
    {
        var link = Create(InviteLinkExpiry.Default);

        link.IsUsableAt(TestData.Now.AddDays(7).AddTicks(-1)).ShouldBeTrue();
        link.IsUsableAt(TestData.Now.AddDays(7)).ShouldBeFalse();
    }

    [Fact]
    public void Registering_uses_the_link_up()
    {
        var link = Create(InviteLinkExpiry.Default);
        var later = TestData.Now.AddHours(1);

        var user = User.Register(Guid.NewGuid(), Username.Create("lena"), DisplayName.Create("Lena"), TimeZoneId.Create("UTC"), UserPreferences.Default, link, later);

        link.UsedAt.ShouldBe(later);
        link.UsedByUserId.ShouldBe(user.Id);
        link.IsUsableAt(later).ShouldBeFalse();
        user.SystemRole.ShouldBe(SystemRole.User);
        user.PullEvents().ShouldBe([new UserRegistered(user.Id, link.Id)]);
    }

    [Fact]
    public void An_expired_link_cannot_be_used()
    {
        var link = Create(InviteLinkExpiry.Create(1));

        Should.Throw<InvalidOperationException>(() => link.Use(TestData.RegisteredUser(), TestData.Now.AddDays(2)));
    }

    [Fact]
    public void An_unused_link_can_be_revoked()
    {
        var link = Create(InviteLinkExpiry.Default);
        link.PullEvents();

        link.Revoke().IsSuccess.ShouldBeTrue();

        link.PullEvents().ShouldBe([new InviteLinkRevoked(link.Id, _admin.Id)]);
    }

    [Fact]
    public void A_used_link_cannot_be_revoked()
    {
        var link = Create(InviteLinkExpiry.Default);
        link.Use(TestData.RegisteredUser(), TestData.Now);
        link.PullEvents();

        link.Revoke().Error.ShouldBe(InviteLink.AlreadyUsed);
        link.PullEvents().ShouldBeEmpty();
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(3, true)]
    [InlineData(7, true)]
    [InlineData(14, true)]
    [InlineData(30, true)]
    [InlineData(0, false)]
    [InlineData(2, false)]
    [InlineData(31, false)]
    public void Expiry_is_one_of_the_presets(int days, bool allowed) =>
        (InviteLinkExpiry.Check(days) is null).ShouldBe(allowed);

    private InviteLink Create(InviteLinkExpiry expiry) =>
        InviteLink.Create(Guid.CreateVersion7(TestData.Now), _admin, "hash", expiry, TestData.Now);
}
