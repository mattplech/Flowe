// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Tasks;

namespace Flowe.Domain.Tests.Tasks;

/// <summary>Requirements §8.3: the card shows a plain-text preview, without Markdown, cut at a word boundary.</summary>
public sealed class DescriptionPreviewTests
{
    [Theory]
    [InlineData("", "")]
    [InlineData("Plain text.", "Plain text.")]
    [InlineData("# Heading\nBody", "Heading Body")]
    [InlineData("- one\n- two\n1. three\n* four", "one two three four")]
    [InlineData("- [ ] open\n- [x] done", "open done")]
    [InlineData("> quoted **bold** and _italic_ and ~~gone~~", "quoted bold and italic and gone")]
    [InlineData("A [link](https://example.com) and ![a picture](p.png)", "A link and a picture")]
    [InlineData("Use `code` here\n```\nvar x = 1;\n```", "Use code here var x = 1;")]
    [InlineData("snake_case_name stays", "snake_case_name stays")]
    [InlineData("Line one\n\n---\n\nLine two", "Line one Line two")]
    [InlineData("<https://example.com> and <b>tags</b>", "https://example.com and tags")]
    public void Removes_the_formatting(string markdown, string preview) =>
        DescriptionPreview.From(markdown).ShouldBe(preview);

    [Fact]
    public void Long_text_is_cut_after_the_last_whole_word()
    {
        var words = string.Join(' ', Enumerable.Repeat("word", 60));

        var preview = DescriptionPreview.From(words);

        preview.Length.ShouldBeLessThanOrEqualTo(DescriptionPreview.MaxLength);
        preview.ShouldEndWith("word…");
    }

    [Fact]
    public void Characters_outside_the_basic_plane_count_once()
    {
        var emoji = string.Concat(Enumerable.Repeat("😀", 250));

        var preview = DescriptionPreview.From(emoji);

        preview.EnumerateRunes().Count().ShouldBe(DescriptionPreview.MaxLength);
    }
}
