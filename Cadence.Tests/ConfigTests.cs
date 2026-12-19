using System.Text.Json.Nodes;
using Cadence.Contracts;
using Cadence.Platform;
using Xunit;

namespace Cadence.Tests;

public class ConfigTests
{
    [Fact]
    public void AFirstRunWritesTheConfigTheMacWouldAccept()
    {
        using var home = new TestHome();
        var store = new ConfigStore(home.Folders);

        Assert.True(store.EnsureDefault("Asia/Kolkata"));
        Assert.False(store.EnsureDefault(), "a second first run must not overwrite settings");

        var root = store.ReadNode();
        Assert.Equal("config/1", root["cadence"]!.GetValue<string>());
        Assert.Equal("04:00", root["dayBoundary"]!.GetValue<string>());
        Assert.Equal("Asia/Kolkata", root["profile"]!["timezone"]!.GetValue<string>());
        Assert.Equal(2, root["reminders"]!.AsArray().Count);
        Assert.Null(root["hotkeys"]);
    }

    [Fact]
    public void ReadingMapsTheFileOntoTheContract()
    {
        using var home = new TestHome();
        var store = new ConfigStore(home.Folders);
        store.EnsureDefault();

        var result = store.Read();
        Assert.True(result.IsOk, result.ToString());
        var config = result.Value!;
        Assert.Equal(SoundLevel.Subtle, config.Sounds);
        Assert.Equal(4, config.DayBoundaryHour);
        Assert.Equal(0, config.DayBoundaryMinute);
        Assert.False(config.NotificationTitles);
        Assert.Single(config.WrapTimes);
        Assert.Equal("17:30", config.WrapTimes[0]);
        Assert.Equal(12, config.Tickets.TitleWindow);
        Assert.Equal("Ctrl+Alt+L", config.HotkeyCapture);
    }

    [Fact]
    public void APatchLeavesKeysThisBuildDoesNotKnow()
    {
        using var home = new TestHome();
        var store = new ConfigStore(home.Folders);
        store.EnsureDefault();
        var root = store.ReadNode();
        root["team"] = new JsonObject { ["timezone"] = "America/Sao_Paulo" };
        root["claudeCode"] = new JsonObject { ["injectPlanAtSessionStart"] = true };
        AtomicFile.WriteAllText(home.Folders.Config, root.ToJsonString(ConfigStore.Options));

        var patched = store.Patch(new ConfigPatchDto(Sounds: SoundLevel.Off, NotificationTitles: true));
        Assert.True(patched.IsOk, patched.ToString());

        var after = store.ReadNode();
        Assert.Equal("off", after["sounds"]!.GetValue<string>());
        Assert.True(after["privacy"]!["notificationTitles"]!.GetValue<bool>());
        Assert.Equal("America/Sao_Paulo", after["team"]!["timezone"]!.GetValue<string>());
        Assert.True(after["claudeCode"]!["injectPlanAtSessionStart"]!.GetValue<bool>());
        Assert.Equal("config/1", after["cadence"]!.GetValue<string>());
    }

    [Fact]
    public void WrapTimesReplaceOnlyTheWrapReminders()
    {
        using var home = new TestHome();
        var store = new ConfigStore(home.Folders);
        store.EnsureDefault();

        var patched = store.Patch(new ConfigPatchDto(WrapTimes: new[] { "16:00", "18:00" }));
        Assert.True(patched.IsOk, patched.ToString());

        var reminders = store.ReadNode()["reminders"]!.AsArray();
        Assert.Equal(3, reminders.Count);
        Assert.Equal("plan", reminders[0]!["kind"]!.GetValue<string>());
        Assert.Equal("16:00", reminders[1]!["at"]!.GetValue<string>());
        Assert.Equal("18:00", reminders[2]!["at"]!.GetValue<string>());
    }

    [Fact]
    public void AnInvalidPatternIsRefusedAndNothingIsWritten()
    {
        using var home = new TestHome();
        var store = new ConfigStore(home.Folders);
        store.EnsureDefault();
        var before = File.ReadAllText(home.Folders.Config);

        var refused = store.Patch(new ConfigPatchDto(Tickets: new TicketRulesDto("([A-Z", "^0+$", 12)));

        Assert.False(refused.IsOk);
        Assert.Equal(CadenceErrorKind.Invalid, refused.Error!.Kind);
        Assert.Equal(before, File.ReadAllText(home.Folders.Config));
    }

    [Fact]
    public void ABoundaryOutsideTheClockIsRefused()
    {
        using var home = new TestHome();
        var store = new ConfigStore(home.Folders);
        store.EnsureDefault();

        Assert.False(store.Patch(new ConfigPatchDto(DayBoundaryHour: 24)).IsOk);
        Assert.False(store.Patch(new ConfigPatchDto(DayBoundaryMinute: 60)).IsOk);
        Assert.True(store.Patch(new ConfigPatchDto(DayBoundaryHour: 5, DayBoundaryMinute: 30)).IsOk);
        Assert.Equal("05:30", store.ReadNode()["dayBoundary"]!.GetValue<string>());
    }

    [Fact]
    public void AConfigWrittenByAnotherFormatIsRefused()
    {
        using var home = new TestHome();
        Directory.CreateDirectory(home.Root);
        AtomicFile.WriteAllText(home.Folders.Config, "{\"cadence\":\"config/9\"}");

        var result = new ConfigStore(home.Folders).Read();

        Assert.False(result.IsOk);
        Assert.Equal(CadenceErrorKind.Invalid, result.Error!.Kind);
    }

    [Fact]
    public void AnAtomicWriteLeavesNoTemporaryFile()
    {
        using var home = new TestHome();
        Directory.CreateDirectory(home.Root);
        var path = Path.Combine(home.Root, "note.json");
        AtomicFile.WriteAllText(path, "{\"a\":1}");
        AtomicFile.WriteAllText(path, "{\"a\":2}");

        Assert.Equal("{\"a\":2}", File.ReadAllText(path));
        Assert.False(File.Exists(path + ".tmp"));
    }
}
