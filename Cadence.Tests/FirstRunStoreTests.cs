using Cadence.Contracts;
using Cadence.Platform;
using Xunit;

namespace Cadence.Tests;

/// <summary>
/// The two facts first run needs from the machine: whether setup has been finished before, and whether the drive the log
/// lives on is encrypted. Both are read rather than assumed, and both say so when they cannot tell.
/// </summary>
public sealed class FirstRunStoreTests
{
    private static string Folder()
    {
        var root = Path.Combine(Path.GetTempPath(), "cadence-firstrun-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        return root;
    }

    [Fact]
    public void AFreshFileHasNotFinishedSetup()
    {
        Assert.False(new WindowsSettings().SetupCompleted);
        Assert.False(WindowsSettings.Load(DataFolders.At(Folder())).SetupCompleted);
    }

    [Fact]
    public void FinishingSetupIsRememberedAcrossARestart()
    {
        var folders = DataFolders.At(Folder());
        new WindowsSettings(SetupCompleted: true).Save(folders);

        Assert.True(WindowsSettings.Load(folders).SetupCompleted);
    }

    [Fact]
    public void FinishingSetupKeepsTheSettingsThatWereAlreadyThere()
    {
        var folders = DataFolders.At(Folder());
        new WindowsSettings(
            Hotkeys: new HotkeySettings("Ctrl+Alt+1", "Ctrl+Alt+2", "Ctrl+Alt+3"),
            Preferences: new WindowsPreferences(ShowTempo: false)).Save(folders);

        var loaded = WindowsSettings.Load(folders);
        var finished = loaded with { SetupCompleted = true };
        finished.Save(folders);

        var again = WindowsSettings.Load(folders);
        Assert.True(again.SetupCompleted);
        Assert.Equal(new HotkeySettings("Ctrl+Alt+1", "Ctrl+Alt+2", "Ctrl+Alt+3"), again.Hotkeys);
        Assert.False(again.EffectivePreferences.ShowTempo);
    }

    [Fact]
    public void AFileThatNeverFinishedSetupWritesNoKeyAtAll()
    {
        var folders = DataFolders.At(Folder());
        new WindowsSettings().Save(folders);

        Assert.DoesNotContain("setupCompleted", File.ReadAllText(folders.WindowsSettings));
    }

    [Fact]
    public void BitLockersOwnWordsDecideTheState()
    {
        Assert.Equal(DiskEncryptionState.On, DiskEncryption.Parse("  Conversion Status:    Fully Encrypted\r\n"));
        Assert.Equal(DiskEncryptionState.Off, DiskEncryption.Parse("  Conversion Status:    Fully Decrypted\r\n"));
        Assert.Equal(DiskEncryptionState.Unknown, DiskEncryption.Parse("  Conversion Status:    Encryption In Progress\r\n"));
        Assert.Equal(DiskEncryptionState.Unknown, DiskEncryption.Parse(""));
        Assert.Equal(DiskEncryptionState.Unknown, DiskEncryption.Parse(null));
    }

    [Fact]
    public void AQueryThatFailsIsUnknownRatherThanOff()
    {
        var refused = DiskEncryption.Read("C:", (_, _) => (1, "Access is denied."));
        Assert.Equal(DiskEncryptionState.Unknown, refused);
    }

    [Fact]
    public void TheDriveIsTakenFromTheFolderTheLogLivesIn()
    {
        var drive = DiskEncryption.DriveOf(Path.GetFullPath(Path.Combine(Path.GetTempPath(), "cadence")));
        // Off Windows there is no drive letter; the parse above covers the states, and this only pins that a real path
        // yields either a letter-and-colon or nothing rather than throwing.
        Assert.True(drive.Length == 0 || (drive.Length == 2 && drive[1] == ':'));
    }
}
