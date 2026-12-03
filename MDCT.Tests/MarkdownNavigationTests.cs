using MarkdownGdi;

namespace MDCT.Tests;

public sealed class MarkdownNavigationTests
{
    [Fact]
    public void DuplicateHeadingsDoNotTakeSlugsOfOtherHeadings()
    {
        var headings = new HeadingBlock[]
        {
            new(0, 1, "Übersicht"),
            new(1, 1, "Übersicht"),
            new(2, 1, "Übersicht 1"),
            new(3, 2, "ÜBERSICHT"),
            new(4, 1, "Übersicht-3")
        };

        var anchors = MarkdownAnchorHelper.BuildHeadingAnchors(headings);

        Assert.Equal(new[] { "#übersicht", "#übersicht-2", "#übersicht-1", "##übersicht-4", "#übersicht-3" },
            anchors.Select(anchor => anchor.Target));
    }

    [Theory]
    [InlineData(" ##Über_Blick ", 2, "über blick", "über-blick")]
    [InlineData("Plain title", null, "plain title", "plain-title")]
    public void HeadingAnchorNormalizesTextAndReadsOptionalLevel(string input, int? level, string text, string slug)
    {
        Assert.True(MarkdownAnchorHelper.TryParseHeadingAnchor(input, out int? actualLevel, out string actualText, out string actualSlug));
        Assert.Equal(level, actualLevel);
        Assert.Equal(text, actualText);
        Assert.Equal(slug, actualSlug);
    }

    [Fact]
    public void FootnoteIndexNumbersFirstUseAndTracksRepeatedReferencePositions()
    {
        string[] lines = ["\\[^escaped] [^First]", "[^other] [^FIRST]", "[^first]: Definition"];
        MarkdownFootnoteIndex index = MarkdownFootnoteHelper.BuildIndex(lines);

        Assert.Equal(2, index.NumbersByLabel.Count);
        Assert.Equal(1, index.NumbersByLabel["first"]);
        Assert.Equal(2, index.NumbersByLabel["other"]);
        Assert.Equal(new MarkdownPosition(0, lines[0].Length), index.FirstReferencePositions["first"]);
        Assert.True(index.TryGetReferencePosition("FIRST", 2, out MarkdownPosition position));
        Assert.Equal(new MarkdownPosition(1, lines[1].Length), position);
        Assert.False(index.TryGetReferencePosition("first", 3, out _));
    }

    [Theory]
    [InlineData(1, "#fnref-note-ä")]
    [InlineData(3, "#fnref-note-ä--3")]
    public void FootnoteOccurrenceAnchorRoundTrips(int occurrence, string expected)
    {
        string anchor = MarkdownFootnoteHelper.BuildReferenceAnchor(" Note_Ä ", occurrence);

        Assert.Equal(expected, anchor);
        Assert.True(MarkdownFootnoteHelper.TryParseReferenceAnchor(anchor, out string label, out int actualOccurrence));
        Assert.Equal("note-ä", label);
        Assert.Equal(occurrence, actualOccurrence);
    }
}
