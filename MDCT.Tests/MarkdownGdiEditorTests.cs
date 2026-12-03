using System.Runtime.InteropServices;
using MarkdownGdi;
using static MDCT.Tests.WinFormsTest;

namespace MDCT.Tests;

public sealed class MarkdownGdiEditorTests
{
    [Theory]
    [InlineData("abc", false, "bc", Keys.Delete)]
    [InlineData("# Heading", false, " Heading", Keys.Delete)]
    [InlineData("abc\ndef", true, "abcdef", Keys.Delete)]
    [InlineData("👩‍💻abc", false, "abc", Keys.Delete)]
    [InlineData("👩‍💻 **bold**", false, " **bold**", Keys.Delete)]
    [InlineData("# Title 👩‍💻", true, "# Title ", Keys.Back)]
    public Task DeletionKeyRaisesChangeAndCanBeUndoneAndRedone(string markdown, bool moveToLineEnd, string expected, Keys key)
        => RunOnSta(() =>
        {
            using var editor = new MarkdownGdiEditor { Size = new Size(480, 320), ThemeMode = EditorThemeMode.Light };
            editor.LoadDocument(markdown, null);
            IntPtr handle = editor.Handle;
            if (moveToLineEnd)
                SendMessage(handle, WmKeyDown, (IntPtr)Keys.End, IntPtr.Zero);

            var changes = new List<string>();
            editor.MarkdownChanged += (_, args) => changes.Add(args.Markdown);

            SendMessage(handle, WmKeyDown, (IntPtr)key, IntPtr.Zero);
            Assert.Equal(expected, editor.Markdown);
            Assert.True(editor.CanUndo);

            editor.UndoCommand();
            Assert.Equal(markdown, editor.Markdown);
            Assert.True(editor.CanRedo);

            editor.RedoCommand();
            Assert.Equal(expected, editor.Markdown);
            Assert.Equal(new[] { expected, markdown, expected }, changes);
        });

    [Fact]
    public Task HeadingLinksResolveToTheirOwnHeadingAfterSlugCollision()
        => RunOnSta(() =>
        {
            using var editor = new MarkdownGdiEditor { Size = new Size(480, 320), ThemeMode = EditorThemeMode.Light };
            editor.LoadDocument("# Intro\n# Intro\n# Intro 1", null);

            Assert.True(editor.NavigateToHeadingAnchor("#intro-1"));
            Assert.Equal(2, editor.CaretPosition.Line);
            Assert.True(editor.NavigateToHeadingAnchor("#intro-2"));
            Assert.Equal(1, editor.CaretPosition.Line);
        });

    [Fact]
    public Task ReplacingASearchMatchInsideATextElementKeepsTheDocumentValid()
        => RunOnSta(() =>
        {
            using var editor = new MarkdownGdiEditor { Size = new Size(480, 320), ThemeMode = EditorThemeMode.Light };
            editor.LoadDocument("ae\u0301b", null);

            Assert.True(editor.Find("\u0301"));
            editor.InsertMarkdownSnippetCommand("x");

            Assert.Equal("axb", editor.Markdown);
            editor.UndoCommand();
            Assert.Equal("ae\u0301b", editor.Markdown);
        });

    private const uint WmKeyDown = 0x0100;

    [DllImport("user32.dll", EntryPoint = "SendMessageW", ExactSpelling = true)]
    private static extern IntPtr SendMessage(IntPtr handle, uint message, IntPtr wParam, IntPtr lParam);
}
