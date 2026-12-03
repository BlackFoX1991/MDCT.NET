using MarkdownGdi;

namespace MDCT.Tests;

public sealed class EditorStateTests
{
    [Theory]
    [InlineData("abc", 1, "ac")]
    [InlineData("abc\ndef", 3, "abcdef")]
    [InlineData("abc\n", 3, "abc")]
    public void DeleteReportsTextChangeEvenWhenCaretStaysInPlace(string input, int column, string expected)
    {
        var document = new DocumentModel();
        document.LoadMarkdown(input);
        var caret = new MarkdownPosition(0, column);
        var state = new EditorState();
        state.SetCaret(caret, false, document);

        bool changed = state.Delete(document);

        Assert.Equal(expected, document.ToMarkdown());
        Assert.Equal(caret, state.Caret);
        Assert.True(changed);
    }

    [Fact]
    public void DeleteAtDocumentEndIsANoOp()
    {
        var document = new DocumentModel();
        document.LoadMarkdown("abc\n");
        var state = new EditorState();
        state.SetCaret(new(1, 0), false, document);
        int version = document.Version;

        Assert.False(state.Delete(document));
        Assert.Equal(version, document.Version);
        Assert.Equal("abc\n", document.ToMarkdown());
    }

    [Fact]
    public void DeletingABackwardSelectionPlacesCaretAtStart()
    {
        var document = new DocumentModel();
        document.LoadMarkdown("abc\ndef");
        var state = new EditorState();
        state.SetCaret(new(1, 2), false, document);
        state.SetCaret(new(0, 1), true, document);
        Assert.Equal("bc\nde", state.GetSelectedText(document));

        Assert.True(state.Delete(document));
        Assert.Equal("af", document.ToMarkdown());
        Assert.Equal(new MarkdownPosition(0, 1), state.Caret);
        Assert.Null(state.Anchor);
    }

    [Fact]
    public void VerticalNavigationRestoresColumnAfterShortAndEmptyLines()
    {
        var document = new DocumentModel();
        document.LoadMarkdown("abcdef\nx\n\nghijkl");
        var state = new EditorState();
        state.SetCaret(new(0, 5), false, document);

        Assert.True(state.MoveDown(document, false));
        Assert.Equal(new MarkdownPosition(1, 1), state.Caret);
        Assert.True(state.MoveDown(document, false));
        Assert.Equal(new MarkdownPosition(2, 0), state.Caret);
        Assert.True(state.MoveDown(document, false));
        Assert.Equal(new MarkdownPosition(3, 5), state.Caret);
        Assert.False(state.MoveDown(document, false));
    }
}
