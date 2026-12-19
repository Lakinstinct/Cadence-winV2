namespace Cadence.Tests;

/// <summary>A throwaway store folder, deleted when the test finishes.</summary>
public sealed class TestHome : IDisposable
{
    public TestHome()
    {
        Root = Path.Combine(Path.GetTempPath(), "cadence-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Root);
        Folders = Platform.DataFolders.At(Root);
    }

    public string Root { get; }
    public Platform.DataFolders Folders { get; }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(Root)) Directory.Delete(Root, recursive: true);
        }
        catch (IOException)
        {
        }
    }
}
