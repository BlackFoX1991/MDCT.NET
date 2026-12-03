using MarkdownGdi;

namespace MDCT.Tests;

public sealed class InlineMarkdownTests
{
    [Theory]
    [InlineData("", "")]
    [InlineData(@"\*literal\* and **bold**", "*literal* and bold")]
    [InlineData("before ![image](image.png) after", "before \uFFFC after")]
    [InlineData("`**literal**` and [link](guide.md)", "**literal** and link")]
    [InlineData("![FG:#32A852](Green ![BG:#5E5A5A](**both**))", "Green both")]
    [InlineData("Vor [^  NOTE  ] nach", "Vor NOTE nach")]
    [InlineData("[^  NOTE  ]", "NOTE")]
    public void VisualPositionsRoundTripForVisibleTextAndWidgets(string source, string displayText)
    {
        InlineParseResult result = InlineMarkdown.Parse(source);

        Assert.Equal(displayText, result.Text);
        Assert.Equal(source.Length + 1, result.SourceToVisual.Length);
        Assert.Equal(result.Text.Length + 1, result.VisualToSource.Length);
        Assert.Equal(source.Length, result.VisualToSource[^1]);
        Assert.All(result.SourceToVisual, column => Assert.InRange(column, 0, displayText.Length));
        Assert.Equal(result.SourceToVisual.Order(), result.SourceToVisual);
        Assert.Equal(result.VisualToSource.Order(), result.VisualToSource);
        for (int visualColumn = 0; visualColumn <= displayText.Length; visualColumn++)
        {
            Assert.Equal(visualColumn, result.SourceToVisual[result.VisualToSource[visualColumn]]);
        }
    }

    [Fact]
    public void LinkTargetKeepsBalancedParenthesesAndBareUrlDoesNotConsumePunctuation()
    {
        InlineParseResult result = InlineMarkdown.Parse("[guide](Docs/Guide(v2).md) (https://example.test/a(b)).");

        Assert.Equal("guide (https://example.test/a(b)).", result.Text);
        Assert.Equal(new[] { "Docs/Guide(v2).md", "https://example.test/a(b)" },
            result.Runs.Where(run => run.IsLink).Select(run => run.Href));
    }

    [Fact]
    public void HiddenPrefixKeepsColumnsUsableWhenItCoversTheEntireLine()
    {
        VisualProjection projection = VisualProjection.HidePrefix("## ", 20);

        Assert.Empty(projection.DisplayText);
        Assert.Equal(new[] { 3 }, projection.VisualToSource);
        Assert.Equal(new[] { 0, 0, 0, 0 }, projection.SourceToVisual);
    }
}
