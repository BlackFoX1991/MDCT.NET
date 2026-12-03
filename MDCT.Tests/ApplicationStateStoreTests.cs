using MarkdownPad;

namespace MDCT.Tests;

public sealed class ApplicationStateStoreTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("{\"OpenDocuments\": [")]
    [InlineData("null")]
    [InlineData("""{"Window":null,"OpenDocuments":null,"RecentFiles":null}""")]
    public void MissingMalformedOrNullSessionValuesProvideSafeDefaults(string? content)
    {
        MarkdownPadApplicationState state = LoadSession(content);

        Assert.NotNull(state.Window);
        Assert.Empty(state.OpenDocuments);
        Assert.Empty(state.RecentFiles);
    }

    [Fact]
    public void NullValuesDoNotDiscardValidUnsavedDocumentSnapshots()
    {
        MarkdownPadApplicationState state = LoadSession("""
            {
              "Window": null,
              "RecentFiles": null,
              "SelectedTabIndex": 1,
              "OpenDocuments": [
                null,
                {"DefaultName": "Draft", "Markdown": "# Unsaved", "Modified": true}
              ]
            }
            """);

        Assert.NotNull(state.Window);
        Assert.Empty(state.RecentFiles);
        Assert.Equal(0, state.SelectedTabIndex);
        MarkdownPadSessionDocument document = Assert.Single(state.OpenDocuments);
        Assert.Equal("Draft", document.DefaultName);
        Assert.Equal("# Unsaved", document.Markdown);
        Assert.True(document.Modified);
        Assert.True(document.HasContentSnapshot);
        Assert.Equal(1f, document.ViewScale);
    }

    private static MarkdownPadApplicationState LoadSession(string? content)
    {
        string path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        try
        {
            if (content is not null)
                File.WriteAllText(path, content);

            return ApplicationStateStore.Load(path);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
