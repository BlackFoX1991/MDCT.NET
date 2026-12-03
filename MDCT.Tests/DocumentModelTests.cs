using MarkdownGdi;

namespace MDCT.Tests;

public sealed class DocumentModelTests
{
    [Theory]
    [InlineData("")]
    [InlineData("\n\n")]
    [InlineData("first\r\n\rsecond\n")]
    [InlineData("Straße\r\n😀")]
    public void GlobalOffsetsRoundTripIncludingEmptyLinesAndEndOfDocument(string input)
    {
        var document = new DocumentModel();
        document.LoadMarkdown(input);

        string normalized = input.Replace("\r\n", "\n").Replace('\r', '\n');
        Assert.Equal(normalized, document.ToMarkdown());
        Assert.Equal(normalized.Split('\n'), document.SnapshotLines());
        for (int index = 0; index <= normalized.Length; index++)
        {
            Assert.Equal(index, document.ToGlobalIndex(document.GlobalToPosition(index)));
        }

        Assert.Equal(new MarkdownPosition(0, 0), document.GlobalToPosition(int.MinValue));
        Assert.Equal(document.GlobalToPosition(normalized.Length), document.GlobalToPosition(int.MaxValue));
    }

    [Fact]
    public void MultilineInsertionAndReversedDeletionUpdateCachedTextAndOffsets()
    {
        var document = new DocumentModel();
        document.LoadMarkdown("abcd\nlast");
        Assert.Equal("abcd\nlast", document.ToMarkdown());
        Assert.Equal(5, document.ToGlobalIndex(new(1, 0)));

        MarkdownPosition caret = document.InsertText(new(0, 2), "X\r\n\rY");

        Assert.Equal(new MarkdownPosition(2, 1), caret);
        Assert.Equal("abX\n\nYcd\nlast", document.ToMarkdown());
        Assert.Equal(9, document.ToGlobalIndex(new(3, 0)));
        Assert.Equal("X\n\nY", document.GetText(caret, new(0, 2)));

        document.DeleteRange(caret, new(0, 2));
        Assert.Equal("abcd\nlast", document.ToMarkdown());
        Assert.Equal(new MarkdownPosition(1, 0), document.GlobalToPosition(5));
    }

    [Fact]
    public void ReplaceLinesCanRemoveAllContentAndKeepAnEditableLine()
    {
        var document = new DocumentModel();
        document.LoadMarkdown("first");
        document.ReplaceLines(document.LineCount, document.LineCount - 1, ["second\r\n"]);
        Assert.Equal(new[] { "first", "second", "" }, document.SnapshotLines());

        document.ReplaceLines(0, document.LineCount - 1, []);
        Assert.Equal(string.Empty, Assert.Single(document.Lines));
        Assert.Equal(new MarkdownPosition(0, 0), document.GlobalToPosition(0));
    }

    [Fact]
    public void ReplaceLinesSnapshotsReplacementWhenProvidedTheLiveLinesView()
    {
        var document = new DocumentModel();
        document.LoadMarkdown("first\nsecond");

        document.ReplaceLines(0, 0, document.Lines);

        Assert.Equal("first\nsecond\nsecond", document.ToMarkdown());
    }
}
