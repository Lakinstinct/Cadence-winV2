using Cadence.Platform;
using Xunit;

namespace Cadence.Tests;

public class FolderTests
{
    [Fact]
    public void EnsureCreatesTheStoreAndItsSixSubfolders()
    {
        using var home = new TestHome();
        Assert.False(home.Folders.Exists());

        home.Folders.Ensure();

        Assert.True(home.Folders.Exists());
        foreach (var name in DataFolders.Subfolders)
            Assert.True(Directory.Exists(Path.Combine(home.Root, name)), name);
        Assert.True(Directory.Exists(home.Folders.Crashes));
        Assert.Equal(Path.Combine(home.Root, "cadence.db"), home.Folders.Database);
        Assert.Equal(Path.Combine(home.Root, "config.json"), home.Folders.Config);
        Assert.Equal(Path.Combine(home.Root, "logs", "cadence.log"), home.Folders.Log);
    }

    [Fact]
    public void EnsureReportsAnAccessOutcomeForEveryFolder()
    {
        using var home = new TestHome();
        var outcomes = home.Folders.Ensure();

        // The root, the six subfolders, and the crash folder inside logs: eight, each with its own outcome.
        Assert.Equal(DataFolders.Subfolders.Count + 2, outcomes.Count);
        Assert.All(outcomes, outcome => Assert.True(
            outcome.Result is Cadence.Security.AclResult.Applied
                or Cadence.Security.AclResult.AlreadyCorrect
                or Cadence.Security.AclResult.UnsupportedPlatform,
            outcome.Detail));
    }

    [Fact]
    public void CadenceHomeOverridesTheDefaultFolder()
    {
        using var home = new TestHome();
        var folders = DataFolders.Default(home.Root);
        Assert.Equal(Path.GetFullPath(home.Root), folders.Root);
    }

    [Fact]
    public void TheDefaultFolderEndsWithTheProductName()
    {
        var folders = DataFolders.Default(string.Empty);
        Assert.EndsWith(AppIdentity.FolderName, folders.Root);
    }
}
