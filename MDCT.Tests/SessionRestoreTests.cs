using MarkdownPad;
using static MDCT.Tests.WinFormsTest;

namespace MDCT.Tests;

public sealed class SessionRestoreTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task InvalidPathRestoresSnapshotAsUntitledOrSkipsOnlyThatEntry(bool hasSnapshot)
        => RunOnSta(() =>
        {
            using var form = new frmMain(new MarkdownPadApplicationState
            {
                SelectedTabIndex = 0,
                OpenDocuments =
                [
                    new()
                    {
                        FilePath = "invalid\0.md",
                        DefaultName = "Recovered",
                        HasContentSnapshot = hasSnapshot,
                        Markdown = "Unsaved draft"
                    },
                    new() { DefaultName = "Next", Markdown = "Intact draft" }
                ]
            });

            TabControl tabs = GetTabs(form);
            Assert.Equal(hasSnapshot ? 2 : 1, tabs.TabPages.Count);
            Assert.Equal("Intact draft", Assert.IsType<padTab>(tabs.TabPages[^1]).Editor.Markdown);
            var selected = Assert.IsType<padTab>(tabs.SelectedTab);
            Assert.Equal(hasSnapshot ? "Recovered" : "Next", selected.DocumentName);
            if (hasSnapshot)
            {
                Assert.True(selected.IsUntitled);
                Assert.True(selected.Modified);
                Assert.Equal("Unsaved draft", selected.Editor.Markdown);
            }
        });

    [Theory]
    [InlineData(1, "Second")]
    [InlineData(2, "Third")]
    [InlineData(3, "Third")]
    public Task TabSelectionUsesOriginalSessionPositionAfterEntriesAreSkipped(int selectedIndex, string expectedName)
        => RunOnSta(() =>
        {
            string missingPath = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            using var form = new frmMain(new MarkdownPadApplicationState
            {
                SelectedTabIndex = selectedIndex,
                OpenDocuments =
                [
                    new() { FilePath = missingPath, HasContentSnapshot = false },
                    new() { DefaultName = "Second" },
                    new() { DefaultName = "Third" },
                    new() { FilePath = missingPath, HasContentSnapshot = false }
                ]
            });

            TabControl tabs = GetTabs(form);
            Assert.Equal(2, tabs.TabPages.Count);
            Assert.Equal(expectedName, Assert.IsType<padTab>(tabs.SelectedTab).DocumentName);
        });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task UnreadableFileKeepsTheSnapshotAsModifiedOrSkipsOnlyThatEntry(bool hasSnapshot)
        => RunOnSta(() =>
        {
            string path = Path.GetTempFileName();
            try
            {
                using var locked = File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
                using var form = new frmMain(new MarkdownPadApplicationState
                {
                    OpenDocuments =
                    [
                        new() { FilePath = path, Markdown = "Recovery text", HasContentSnapshot = hasSnapshot },
                        new() { DefaultName = "Next" }
                    ]
                });

                TabControl tabs = GetTabs(form);
                Assert.Equal(hasSnapshot ? 2 : 1, tabs.TabPages.Count);
                var selected = Assert.IsType<padTab>(tabs.SelectedTab);
                if (hasSnapshot)
                {
                    Assert.Equal(path, selected.FilePath);
                    Assert.Equal("Recovery text", selected.Editor.Markdown);
                    Assert.True(selected.Modified);
                }
                else
                {
                    Assert.Equal("Next", selected.DocumentName);
                }
            }
            finally
            {
                File.Delete(path);
            }
        });

    [Fact]
    public Task ReadableUnchangedFileIsRestoredFromDisk()
        => RunOnSta(() =>
        {
            string path = Path.GetTempFileName();
            try
            {
                File.WriteAllText(path, "# On disk\r\nLast line");
                using var form = new frmMain(new MarkdownPadApplicationState
                {
                    OpenDocuments = [new() { FilePath = path, Markdown = "Older snapshot", ViewScale = 1.5f }]
                });

                var tab = Assert.IsType<padTab>(GetTabs(form).SelectedTab);
                Assert.Equal(path, tab.FilePath);
                Assert.Equal("# On disk\nLast line", tab.Editor.Markdown);
                Assert.False(tab.Modified);
                Assert.Equal(1.5f, tab.ViewScale);
            }
            finally
            {
                File.Delete(path);
            }
        });

    private static TabControl GetTabs(frmMain form)
        => Assert.IsType<TabControl>(Assert.Single(form.Controls.Find("tabControl1", searchAllChildren: true)));
}
