using MarkdownGdi;

namespace MDCT.Tests;

public sealed class MarkdownParserTests
{
    [Theory]
    [InlineData("![one](one.png) ![two](two.png)")]
    [InlineData("![one](one.png) (caption)")]
    [InlineData("![one](one.png(foo)")]
    [InlineData("![one](one.png\\)")]
    [InlineData("![one](<one.png)")]
    public void OnlyOneCompleteImageTokenCanBeAStandaloneImage(string source)
    {
        Assert.IsType<ParagraphBlock>(Assert.Single(MarkdownParser.Parse([source])));
    }

    [Theory]
    [InlineData(" ![diagram](images/plot(v2).png)  ", "images/plot(v2).png")]
    [InlineData("![diagram](<images/plot v2).png>)", "images/plot v2).png")]
    [InlineData("![diagram](images/plot\\).png)", "images/plot\\).png")]
    public void StandaloneImageAndInlineImageAgreeOnTheirSource(string source, string destination)
    {
        var image = Assert.IsType<ImageBlock>(Assert.Single(MarkdownParser.Parse([source])));
        InlineRun run = Assert.Single(InlineMarkdown.Parse(source.Trim()).Runs);

        Assert.Equal("diagram", image.AltText);
        Assert.Equal(destination, image.Source);
        Assert.Equal(InlineRunKind.Image, run.Kind);
        Assert.Equal(image.Source, run.Source);
    }

    [Theory]
    [InlineData("2147483648. too large")]
    [InlineData("999999999999999999999999. too large")]
    [InlineData("٢. unsupported digits")]
    public void UnrepresentableListNumberRemainsVisibleAsParagraph(string source)
    {
        var blocks = MarkdownParser.Parse(["intro", source, "7. valid"]);

        Assert.Collection(blocks,
            block =>
            {
                var paragraph = Assert.IsType<ParagraphBlock>(block);
                Assert.Equal((0, 1), (paragraph.StartLine, paragraph.EndLine));
            },
            block =>
            {
                var list = Assert.IsType<ListBlock>(block);
                Assert.Equal(2, list.StartLine);
                Assert.Equal(7, Assert.Single(list.Items).OrderedNumber);
            });
    }

    [Fact]
    public void NestedTaskListPreservesMarkerAndContentColumns()
    {
        var block = Assert.IsType<ListBlock>(Assert.Single(
            MarkdownParser.Parse(["2147483647. Header", "  - [X] Done", "  - [x]literal", "2. Next"])));

        Assert.True(block.IsOrdered);
        Assert.Equal(new[] { 0, 1, 1, 0 }, block.Items.Select(item => item.Level));
        Assert.Equal(int.MaxValue, block.Items[0].OrderedNumber);
        ListItem task = block.Items[1];
        Assert.True(task.IsChecked);
        Assert.Equal((4, 3, 8), (task.TaskMarkerStartColumn, task.TaskMarkerLength, task.ContentStartColumn));
        Assert.Equal("Done", task.Text);
        Assert.False(block.Items[2].IsTask);
        Assert.Equal("[x]literal", block.Items[2].Text);
    }

    [Fact]
    public void TableStopsOnWrongColumnCountAndPreservesEscapedPipesAndAlignment()
    {
        var blocks = MarkdownParser.Parse(
            ["| X | Y | Z |", "| :--- | :---: | ---: |", "| a\\|b | | c |", "| too few | cells |"]);

        Assert.Collection(blocks,
            block =>
            {
                var table = Assert.IsType<TableBlock>(block);
                Assert.Equal((0, 2), (table.StartLine, table.EndLine));
                Assert.Equal(new[] { TableAlignment.Left, TableAlignment.Center, TableAlignment.Right }, table.Alignments);
                Assert.Equal(new[] { "a|b", "", "c" }, table.Rows[1].Cells);
                Assert.Equal(2, table.Rows[1].SourceLine);
            },
            block => Assert.Equal(3, Assert.IsType<ParagraphBlock>(block).StartLine));
    }

    [Fact]
    public void FenceRequiresMatchingCharacterAndLength()
    {
        var blocks = MarkdownParser.Parse(["````cs", "```", "~~~~", "   `````", "# Heading"]);

        Assert.Collection(blocks,
            block =>
            {
                var code = Assert.IsType<CodeFenceBlock>(block);
                Assert.Equal((0, 3), (code.StartLine, code.EndLine));
                Assert.Equal("cs", code.Language);
            },
            block => Assert.IsType<HeadingBlock>(block));
    }

    [Fact]
    public void UnclosedFenceKeepsFollowingHeadingEditable()
    {
        var blocks = MarkdownParser.Parse(["```cs", "line", "# Heading"]);

        Assert.Collection(blocks,
            block => Assert.Equal(1, Assert.IsType<ParagraphBlock>(block).EndLine),
            block => Assert.Equal(2, Assert.IsType<HeadingBlock>(block).StartLine));
    }
}
