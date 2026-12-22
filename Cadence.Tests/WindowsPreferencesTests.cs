using Cadence.Platform;
using Xunit;

namespace Cadence.Tests;

/// <summary>
/// <c>windows.json</c>'s preferences block: the Mac's General settings that mean something on this side. Each one is a
/// choice the app obeys, so the file has to keep it exactly and has to survive being damaged.
/// </summary>
public sealed class WindowsPreferencesTests
{
    private static string Folder()
    {
        var root = Path.Combine(Path.GetTempPath(), "cadence-prefs-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        return root;
    }

    [Fact]
    public void TheDefaultsAreWhatTheMacStartsWith()
    {
        var defaults = new WindowsPreferences();
        Assert.True(defaults.ShowTempo);
        Assert.True(defaults.ShowStreak);
        Assert.False(defaults.AgentSound);
        Assert.False(defaults.Discreet);
    }

    [Fact]
    public void ThePreferencesComeBackExactlyAsTheyWentIn()
    {
        var folders = DataFolders.At(Folder());
        var saved = new WindowsSettings(Preferences: new WindowsPreferences(ShowTempo: false, ShowStreak: false, AgentSound: true, Discreet: true));
        saved.Save(folders);

        var loaded = WindowsSettings.Load(folders);

        Assert.Equal(new WindowsPreferences(ShowTempo: false, ShowStreak: false, AgentSound: true, Discreet: true), loaded.EffectivePreferences);
        Assert.Equal(saved.Hotkeys ?? WindowsSettings.DefaultHotkeys, loaded.Hotkeys ?? WindowsSettings.DefaultHotkeys);
    }

    [Fact]
    public void AFileWithNoPreferencesBlockReadsAsTheDefaults()
    {
        var folders = DataFolders.At(Folder());
        new WindowsSettings().Save(folders);
        File.WriteAllText(folders.WindowsSettings, "{\"fontFace\":\"auto\"}");

        Assert.Equal(new WindowsPreferences(), WindowsSettings.Load(folders).EffectivePreferences);
    }

    [Fact]
    public void OneDamagedPreferenceTakesItsDefaultAndLeavesTheOthers()
    {
        var folders = DataFolders.At(Folder());
        new WindowsSettings().Save(folders);
        File.WriteAllText(
            folders.WindowsSettings,
            "{\"preferences\":{\"showTempo\":\"yes please\",\"showStreak\":false,\"agentSound\":true,\"discreet\":false}}");

        var loaded = WindowsSettings.Load(folders);

        Assert.True(loaded.EffectivePreferences.ShowTempo);
        Assert.False(loaded.EffectivePreferences.ShowStreak);
        Assert.True(loaded.EffectivePreferences.AgentSound);
    }

    [Fact]
    public void ADamagedFileNeverStopsTheAppStarting()
    {
        var folders = DataFolders.At(Folder());
        new WindowsSettings().Save(folders);
        File.WriteAllText(folders.WindowsSettings, "{ this is not json");

        var loaded = WindowsSettings.Load(folders);

        Assert.Null(loaded.Preferences);
        Assert.Equal(new WindowsPreferences(), loaded.EffectivePreferences);
    }
}
