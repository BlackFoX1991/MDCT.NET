using MarkdownGdi;

namespace MDCT.Tests;

public sealed class UnicodeEditingTests
{
    [Theory]
    [InlineData("😀")]
    [InlineData("e\u0301")]
    [InlineData("🇩🇪")]
    [InlineData("👩‍💻")]
    public void ArrowsAndDeletionTreatATextElementAsOneCharacter(string element)
    {
        var document = new DocumentModel();
        document.LoadMarkdown("a" + element + "b");
        var editor = new EditorState();
        editor.SetCaret(new(0, 1), false, document);

        Assert.True(editor.MoveRight(document, false));
        Assert.Equal(new MarkdownPosition(0, 1 + element.Length), editor.Caret);
        Assert.True(editor.MoveLeft(document, false));
        Assert.Equal(new MarkdownPosition(0, 1), editor.Caret);
        Assert.True(editor.MoveRight(document, true));
        Assert.Equal(element, editor.GetSelectedText(document));
        Assert.True(editor.Delete(document));
        Assert.Equal("ab", document.ToMarkdown());

        editor.InsertText(document, element);
        Assert.True(editor.Backspace(document));
        Assert.Equal("ab", document.ToMarkdown());
        editor.InsertText(document, element);
        Assert.True(editor.MoveLeft(document, false));
        Assert.True(editor.Delete(document));
        Assert.Equal("ab", document.ToMarkdown());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ReplacingAPartialSelectionReplacesTheEntireTextElement(bool backwards)
    {
        var document = new DocumentModel();
        document.LoadMarkdown("a👩‍💻b");
        var editor = new EditorState();
        var start = new MarkdownPosition(0, 3);
        var end = new MarkdownPosition(0, 4);
        editor.Restore(backwards ? start : end, backwards ? end : start, document);

        Assert.True(editor.InsertText(document, "x"));
        Assert.Equal("axb", document.ToMarkdown());
        Assert.Equal(new MarkdownPosition(0, 2), editor.Caret);
    }

    [Fact]
    public void ReplacingASelectionKeepsItsInsertionPointWhenTheSurroundingCharactersCouldJoin()
    {
        var document = new DocumentModel();
        document.LoadMarkdown("🇩x🇪");
        var editor = new EditorState();
        editor.Restore(new(0, 3), new(0, 2), document);

        Assert.True(editor.InsertText(document, "y"));
        Assert.Equal("🇩y🇪", document.ToMarkdown());
    }

    [Fact]
    public void VerticalNavigationSnapsToABoundaryButKeepsThePreferredColumn()
    {
        var document = new DocumentModel();
        document.LoadMarkdown("1234\na👩‍💻b\n1234");
        var editor = new EditorState();
        editor.SetCaret(new(0, 4), false, document);

        Assert.True(editor.MoveDown(document, false));
        Assert.Equal(new MarkdownPosition(1, 6), editor.Caret);
        Assert.True(editor.MoveDown(document, false));
        Assert.Equal(new MarkdownPosition(2, 4), editor.Caret);
        editor.SetCaret(new(1, 2), false, document);
        Assert.Equal(new MarkdownPosition(1, 1), editor.Caret);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void MergingLinesLeavesCaretAtABoundaryWhenTextElementsJoin(bool backwards)
    {
        var document = new DocumentModel();
        document.LoadMarkdown("e\n\u0301x");
        var editor = new EditorState();
        editor.SetCaret(backwards ? new(1, 0) : new(0, 1), false, document);

        Assert.True(backwards ? editor.Backspace(document) : editor.Delete(document));
        Assert.Equal("e\u0301x", document.ToMarkdown());
        Assert.Equal(new MarkdownPosition(0, 0), editor.Caret);
        Assert.True(editor.MoveRight(document, false));
        Assert.Equal(new MarkdownPosition(0, 2), editor.Caret);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DirectDeletionFromInsideATextElementRemovesItEntirely(bool backwards)
    {
        var document = new DocumentModel();
        document.LoadMarkdown("a😀b");

        MarkdownPosition caret = backwards ? document.Backspace(new(0, 2)) : document.DeleteForward(new(0, 2));
        Assert.Equal("ab", document.ToMarkdown());
        Assert.Equal(new MarkdownPosition(0, 1), caret);
    }
}
