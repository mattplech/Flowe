// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Common;
using Flowe.Domain.Tags;

namespace Flowe.Domain.Tests.Tags;

/// <summary>Requirements §8.6: tag names, unique within the project regardless of letter case, the tag limit and editing a tag.</summary>
public sealed class TagTests
{
    private static readonly Guid ProjectId = Guid.NewGuid();

    [Theory]
    [InlineData("", "required")]
    [InlineData("   ", "required")]
    [InlineData("A name that is longer than the 32 characters allowed", "too_long")]
    [InlineData("Front\u200Bend", "invalid_characters")]
    public void Names_are_single_line_and_1_to_32_characters(string name, string code) =>
        TagName.Check(name)!.Code.ShouldBe(code);

    [Fact]
    public void Names_are_trimmed() => TagName.Create("  Design ").Value.ShouldBe("Design");

    [Fact]
    public void A_new_tag_is_recorded()
    {
        var catalog = new TagCatalog(ProjectId, []);
        var id = Guid.NewGuid();

        var tag = catalog.Add(id, TagName.Create("Design"), PaletteColor.Rose, TestData.Now).Value!;

        (tag.Name.Value, tag.Color, tag.CreatedAt, tag.Version, tag.Revision).ShouldBe(("Design", PaletteColor.Rose, TestData.Now, 1, 1L));
        tag.PullEvents().ShouldHaveSingleItem().ShouldBe(new TagCreated(ProjectId, id, "Design"));
    }

    [Fact]
    public void Names_are_unique_regardless_of_letter_case()
    {
        var catalog = new TagCatalog(ProjectId, []);
        var design = catalog.Add(Guid.NewGuid(), TagName.Create("Design"), PaletteColor.Rose, TestData.Now).Value!;

        catalog.Add(Guid.NewGuid(), TagName.Create("DESIGN"), PaletteColor.Blue, TestData.Now).Error.ShouldBe(TagCatalog.NameTaken);
        catalog.CheckName(TagName.Create("design"), renamedTagId: design.Id).ShouldBeNull();
        catalog.CheckName(TagName.Create("design")).ShouldBe(TagCatalog.NameTaken);
    }

    [Fact]
    public void A_project_has_at_most_200_tags()
    {
        var catalog = new TagCatalog(ProjectId, []);
        for (var i = 0; i < Tag.MaxPerProject; i++)
        {
            catalog.Add(Guid.NewGuid(), TagName.Create($"Tag {i}"), PaletteColor.Blue, TestData.Now).Error.ShouldBeNull();
        }

        catalog.Add(Guid.NewGuid(), TagName.Create("One more"), PaletteColor.Blue, TestData.Now).Error.ShouldBe(TagCatalog.LimitReached);
    }

    [Fact]
    public void Renaming_and_recoloring_count_as_one_edit_with_an_event_each()
    {
        var tag = NewTag("Design", PaletteColor.Rose);

        tag.Update(TagName.Create("UX"), PaletteColor.Violet, expectedVersion: 1).IsSuccess.ShouldBeTrue();

        (tag.Name.Value, tag.Color, tag.Version, tag.Revision).ShouldBe(("UX", PaletteColor.Violet, 2, 2L));
        tag.PullEvents().ShouldBe(
        [
            new TagRenamed(ProjectId, tag.Id, "Design", "UX"),
            new TagRecolored(ProjectId, tag.Id, "UX", PaletteColor.Rose, PaletteColor.Violet),
        ]);
    }

    [Fact]
    public void An_edit_made_on_an_older_version_is_a_conflict_and_one_that_changes_nothing_is_no_change()
    {
        var tag = NewTag("Design", PaletteColor.Rose);

        tag.Update(TagName.Create("UX"), null, expectedVersion: 2).Error.ShouldBe(Versions.Conflict);
        tag.Update(TagName.Create("Design"), PaletteColor.Rose, expectedVersion: null).IsSuccess.ShouldBeTrue();

        (tag.Name.Value, tag.Version).ShouldBe(("Design", 1));
        tag.PullEvents().ShouldBeEmpty();
    }

    [Fact]
    public void Deleting_a_tag_is_recorded_with_its_name()
    {
        var tag = NewTag("Design", PaletteColor.Rose);

        tag.Delete();

        tag.PullEvents().ShouldHaveSingleItem().ShouldBe(new TagDeleted(ProjectId, tag.Id, "Design"));
    }

    private static Tag NewTag(string name, PaletteColor color)
    {
        var tag = new TagCatalog(ProjectId, []).Add(Guid.NewGuid(), TagName.Create(name), color, TestData.Now).Value!;
        tag.PullEvents();
        return tag;
    }
}
