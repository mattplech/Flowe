// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Common;
using Flowe.Domain.Projects;
using Flowe.Domain.Tags;

namespace Flowe.Domain.Tests.Projects;

/// <summary>Requirements §7.1: project tags, unique within the project regardless of letter case, at most 20.</summary>
public sealed class ProjectTagTests
{
    [Fact]
    public void A_new_project_starts_with_its_project_tags_in_order_without_events_of_their_own()
    {
        var project = Create([new(TagName.Create("Design"), PaletteColor.Rose), new(TagName.Create("Q1"), PaletteColor.Blue)]);

        project.Tags.Select(tag => (tag.Name.Value, tag.Color, tag.Version)).ShouldBe([("Design", PaletteColor.Rose, 1), ("Q1", PaletteColor.Blue, 1)]);
        project.PullEvents().ShouldHaveSingleItem().ShouldBeOfType<ProjectCreated>();
    }

    [Fact]
    public void A_new_project_refuses_duplicate_names_and_more_than_20_project_tags()
    {
        Project.CheckNewTags([new(TagName.Create("Design"), PaletteColor.Rose), new(TagName.Create("design"), PaletteColor.Blue)])
            .ShouldBe(Project.TagNameTaken);
        Project.CheckNewTags([.. Enumerable.Range(0, Project.MaxTags + 1).Select(i => new NewProjectTag(TagName.Create($"T{i}"), PaletteColor.Blue))])
            .ShouldBe(Project.TagLimitReached);
        Should.Throw<ArgumentException>(() => Create([new(TagName.Create("A"), PaletteColor.Rose), new(TagName.Create("a"), PaletteColor.Rose)]));
    }

    [Fact]
    public void Adding_a_project_tag_is_recorded_and_its_name_must_be_new()
    {
        var project = NewProject([new(TagName.Create("Design"), PaletteColor.Rose)]);
        var id = Guid.NewGuid();

        project.AddTag(id, TagName.Create("Q1"), PaletteColor.Amber, TestData.Now).IsSuccess.ShouldBeTrue();
        project.AddTag(Guid.NewGuid(), TagName.Create("DESIGN"), PaletteColor.Amber, TestData.Now).Error.ShouldBe(Project.TagNameTaken);

        project.Tags.Select(tag => tag.Name.Value).ShouldBe(["Design", "Q1"]);
        project.PullEvents().ShouldHaveSingleItem().ShouldBe(new ProjectTagCreated(project.Id, id, "Q1"));
    }

    [Fact]
    public void A_project_has_at_most_20_project_tags()
    {
        var project = NewProject([]);
        for (var i = 0; i < Project.MaxTags; i++)
        {
            project.AddTag(Guid.NewGuid(), TagName.Create($"T{i}"), PaletteColor.Blue, TestData.Now).IsSuccess.ShouldBeTrue();
        }

        project.AddTag(Guid.NewGuid(), TagName.Create("One more"), PaletteColor.Blue, TestData.Now).Error.ShouldBe(Project.TagLimitReached);
    }

    [Fact]
    public void Editing_a_project_tag_checks_its_own_version_and_the_other_names()
    {
        var project = NewProject([new(TagName.Create("Design"), PaletteColor.Rose), new(TagName.Create("Q1"), PaletteColor.Blue)]);
        var design = project.Tags[0];
        var projectVersion = project.Version;

        project.UpdateTag(design.Id, TagName.Create("q1"), null, null).Error.ShouldBe(Project.TagNameTaken);
        project.UpdateTag(design.Id, null, PaletteColor.Teal, expectedVersion: 2).Error.ShouldBe(Versions.Conflict);
        project.UpdateTag(Guid.NewGuid(), null, PaletteColor.Teal, null).Error.ShouldBe(Project.TagNotFound);
        project.UpdateTag(design.Id, TagName.Create("UX"), PaletteColor.Teal, expectedVersion: 1).IsSuccess.ShouldBeTrue();

        (design.Name.Value, design.Color, design.Version).ShouldBe(("UX", PaletteColor.Teal, 2));
        project.Version.ShouldBe(projectVersion);
        project.PullEvents().ShouldBe(
        [
            new ProjectTagRenamed(project.Id, design.Id, "Design", "UX"),
            new ProjectTagRecolored(project.Id, design.Id, "UX", PaletteColor.Rose, PaletteColor.Teal),
        ]);
    }

    [Fact]
    public void Deleting_a_project_tag_is_recorded_and_deleting_it_again_changes_nothing()
    {
        var project = NewProject([new(TagName.Create("Design"), PaletteColor.Rose)]);
        var design = project.Tags[0];

        project.DeleteTag(design.Id);
        project.DeleteTag(design.Id);

        project.Tags.ShouldBeEmpty();
        project.PullEvents().ShouldHaveSingleItem().ShouldBe(new ProjectTagDeleted(project.Id, design.Id, "Design"));
    }

    private static Project NewProject(IReadOnlyList<NewProjectTag> tags)
    {
        var project = Create(tags);
        project.PullEvents();
        return project;
    }

    private static Project Create(IReadOnlyList<NewProjectTag> tags) =>
        Project.Create(
            Guid.NewGuid(),
            ProjectKey.Create("WEB"),
            ProjectName.Create("Website"),
            MarkdownText.Empty,
            PaletteColor.Blue,
            Guid.NewGuid(),
            TestData.Now,
            tags,
            Guid.NewGuid);
}
