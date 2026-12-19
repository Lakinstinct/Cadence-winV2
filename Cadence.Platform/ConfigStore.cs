using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Cadence.Contracts;

namespace Cadence.Platform;

/// <summary>Raised when a settings change would write a config the macOS app would refuse.</summary>
public sealed class ConfigValidationException : Exception
{
    public ConfigValidationException(string field, string reason) : base($"{field}: {reason}") => Field = field;
    public string Field { get; }
}

/// <summary>
/// <c>config.json</c> in the store folder, in exactly the shape the macOS app writes and validates. That matters: the
/// Mac's validator rejects an unknown key, so this file carries no Windows-only settings and nothing invented. Anything
/// the Windows shell needs for itself lives in <see cref="WindowsSettings"/>.
///
/// Reads keep every key, including ones this build does not understand, so a config written by a newer Mac survives a
/// patch here. Writes are atomic and owner-only.
/// </summary>
public sealed class ConfigStore
{
    public const string Format = "config/1";

    private static readonly string[] Workdays = { "mon", "tue", "wed", "thu", "fri" };

    private readonly DataFolders _folders;
    private readonly string? _accountName;

    public ConfigStore(DataFolders folders, string? accountName = null)
    {
        _folders = folders ?? throw new ArgumentNullException(nameof(folders));
        _accountName = accountName;
    }

    public string Path => _folders.Config;

    /// <summary>The config the interface reads, or a failure that names why it could not be read.</summary>
    public CadenceResult<ConfigDto> Read()
    {
        try
        {
            var node = ReadNode();
            return CadenceResult<ConfigDto>.Ok(ToDto(node));
        }
        catch (ConfigValidationException invalid)
        {
            return CadenceResult<ConfigDto>.Fail(new CadenceError(CadenceErrorKind.Invalid, "Your settings could not be read.", invalid.Message));
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException or JsonException)
        {
            return CadenceResult<ConfigDto>.Fail(new CadenceError(CadenceErrorKind.Denied, "Your settings could not be read.", failure.Message));
        }
    }

    /// <summary>
    /// Applies only the keys the caller set, keeps everything else exactly as it was, validates the result the way the
    /// Mac does, then writes it atomically. Returns the saved config, not the requested one, so the caller shows what
    /// actually landed.
    /// </summary>
    public CadenceResult<ConfigDto> Patch(ConfigPatchDto patch)
    {
        try
        {
            var root = ReadNode();
            if (patch.Sounds is { } sounds) root["sounds"] = SoundName(sounds);
            if (patch.NotificationTitles is { } titles) Privacy(root)["notificationTitles"] = titles;
            if (patch.DayBoundaryHour is not null || patch.DayBoundaryMinute is not null)
            {
                var current = ParseBoundary(root["dayBoundary"]?.GetValue<string>());
                var h = patch.DayBoundaryHour ?? current.Hour;
                var m = patch.DayBoundaryMinute ?? current.Minute;
                if (h is < 0 or > 23) throw new ConfigValidationException("dayBoundary", "the hour must be 0 to 23");
                if (m is < 0 or > 59) throw new ConfigValidationException("dayBoundary", "the minute must be 0 to 59");
                root["dayBoundary"] = $"{h:00}:{m:00}";
            }
            if (patch.Tickets is { } tickets)
            {
                if (!IsValidPattern(tickets.Pattern)) throw new ConfigValidationException("tickets.pattern", "that is not a regular expression");
                if (!IsValidPattern(tickets.SelfInitiated)) throw new ConfigValidationException("tickets.selfInitiated", "that is not a regular expression");
                if (tickets.TitleWindow is < 1 or > 64) throw new ConfigValidationException("tickets.titleWindow", "it must be between 1 and 64");
                var node = Tickets(root);
                node["pattern"] = tickets.Pattern;
                node["selfInitiated"] = tickets.SelfInitiated;
                node["titleWindow"] = tickets.TitleWindow;
            }
            if (patch.Reminders is { } reminders)
            {
                root["reminders"] = Reminders(reminders);
            }
            if (patch.WrapTimes is { } wrapTimes)
            {
                foreach (var time in wrapTimes)
                    if (!IsClockTime(time)) throw new ConfigValidationException("reminders", $"'{time}' is not a time of day");
                ApplyWrapTimes(root, wrapTimes);
            }
            var saved = ToDto(root);
            AtomicFile.WriteAllText(_folders.Config, root.ToJsonString(Options), _accountName);
            return CadenceResult<ConfigDto>.Ok(saved);
        }
        catch (ConfigValidationException invalid)
        {
            return CadenceResult<ConfigDto>.Fail(new CadenceError(CadenceErrorKind.Invalid, "That setting cannot be saved.", invalid.Message));
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException or JsonException)
        {
            return CadenceResult<ConfigDto>.Fail(new CadenceError(CadenceErrorKind.Denied, "Your settings could not be saved.", failure.Message));
        }
    }

    /// <summary>
    /// Writes the config a first run starts from: the same defaults the Mac ships, with the machine's own time zone and
    /// no employer-specific values. It refuses to overwrite an existing file.
    /// </summary>
    public bool EnsureDefault(string? timezone = null)
    {
        if (File.Exists(_folders.Config)) return false;
        var root = new JsonObject
        {
            ["cadence"] = Format,
            ["profile"] = new JsonObject
            {
                ["timezone"] = timezone ?? TimeZoneInfo.Local.Id,
            },
            ["workdays"] = new JsonArray(Workdays.Select(day => JsonValue.Create(day)).ToArray()),
            ["dayBoundary"] = "04:00",
            ["reminders"] = new JsonArray(
                new JsonObject { ["kind"] = "plan", ["after"] = "dayStart+2m" },
                new JsonObject { ["kind"] = "wrap", ["at"] = "17:30" }),
            ["tickets"] = new JsonObject
            {
                ["pattern"] = @"\b(?<key>[A-Z][A-Z0-9]{1,9}-(?<num>\d{3,8}))\b",
                ["titleWindow"] = 12,
                ["selfInitiated"] = "^0+$",
            },
            ["sounds"] = "subtle",
            ["privacy"] = new JsonObject
            {
                ["notificationTitles"] = false,
                ["exportSpans"] = false,
                ["projectAliases"] = true,
            },
            ["collectors"] = new JsonObject(),
        };
        AtomicFile.WriteAllText(_folders.Config, root.ToJsonString(Options), _accountName);
        return true;
    }

    /// <summary>The raw document, for a caller that needs a key this build does not type.</summary>
    public JsonObject ReadNode()
    {
        if (!File.Exists(_folders.Config)) throw new ConfigValidationException("config.json", "there is no config yet");
        var text = File.ReadAllText(_folders.Config);
        if (JsonNode.Parse(text) is not JsonObject root) throw new ConfigValidationException("config.json", "it is not a JSON object");
        var marker = root["cadence"]?.GetValue<string>();
        if (marker is not null && marker != Format) throw new ConfigValidationException("cadence", $"it says '{marker}', not '{Format}'");
        return root;
    }

    public static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    // ---- mapping -------------------------------------------------------------------------------------------

    private static ConfigDto ToDto(JsonObject root)
    {
        var sounds = root["sounds"]?.GetValue<string>() switch
        {
            "off" => SoundLevel.Off,
            "full" => SoundLevel.Full,
            _ => SoundLevel.Subtle,
        };

        var reminders = new List<ReminderDto>();
        if (root["reminders"] is JsonArray array)
        {
            foreach (var item in array.OfType<JsonObject>())
            {
                var kind = item["kind"]?.GetValue<string>() switch
                {
                    "plan" => ReminderKind.Plan,
                    "wrap" => ReminderKind.Wrap,
                    _ => (ReminderKind?)null,
                };
                if (kind is null) continue;
                reminders.Add(new ReminderDto(kind.Value, item["at"]?.GetValue<string>(), item["after"]?.GetValue<string>()));
            }
        }

        var collectors = new List<CollectorConfigDto>();
        if (root["collectors"] is JsonObject collectorObject)
        {
            foreach (var (name, value) in collectorObject)
            {
                if (value is not JsonObject entry) continue;
                collectors.Add(new CollectorConfigDto(
                    name,
                    entry["enabled"]?.GetValue<bool>() ?? false,
                    entry["builtin"]?.GetValue<string>(),
                    (entry["command"] as JsonArray)?.Select(node => node?.GetValue<string>() ?? string.Empty).ToArray() ?? Array.Empty<string>(),
                    (entry["env"] as JsonObject)?.ToDictionary(pair => pair.Key, pair => pair.Value?.GetValue<string>() ?? string.Empty)
                        ?? new Dictionary<string, string>(),
                    ParseEveryMinutes(entry["every"]?.GetValue<string>()),
                    (entry["at"] as JsonArray)?.Select(node => node?.GetValue<string>() ?? string.Empty).ToArray() ?? Array.Empty<string>()));
            }
        }

        var tickets = root["tickets"] as JsonObject;
        var ticketRules = new TicketRulesDto(
            tickets?["pattern"]?.GetValue<string>() ?? @"\b(?<key>[A-Z][A-Z0-9]{1,9}-(?<num>\d{3,8}))\b",
            tickets?["selfInitiated"]?.GetValue<string>() ?? "^0+$",
            tickets?["titleWindow"]?.GetValue<int>() ?? 12);

        var boundary = ParseBoundary(root["dayBoundary"]?.GetValue<string>());

        return new ConfigDto(
            sounds,
            reminders,
            collectors,
            ticketRules,
            boundary.Hour,
            boundary.Minute,
            Privacy(root)["notificationTitles"]?.GetValue<bool>() ?? false,
            reminders.Where(reminder => reminder.Kind == ReminderKind.Wrap && reminder.At is not null).Select(reminder => reminder.At!).ToArray(),
            WindowsSettings.DefaultHotkeys.Capture,
            WindowsSettings.DefaultHotkeys.QuickNote,
            WindowsSettings.DefaultHotkeys.Discreet);
    }

    private static JsonObject Privacy(JsonObject root)
    {
        if (root["privacy"] is JsonObject existing) return existing;
        var created = new JsonObject { ["notificationTitles"] = false, ["exportSpans"] = false, ["projectAliases"] = true };
        root["privacy"] = created;
        return created;
    }

    private static JsonObject Tickets(JsonObject root)
    {
        if (root["tickets"] is JsonObject existing) return existing;
        var created = new JsonObject
        {
            ["pattern"] = @"\b(?<key>[A-Z][A-Z0-9]{1,9}-(?<num>\d{3,8}))\b",
            ["titleWindow"] = 12,
            ["selfInitiated"] = "^0+$",
        };
        root["tickets"] = created;
        return created;
    }

    private static JsonArray Reminders(IReadOnlyList<ReminderDto> reminders)
    {
        var array = new JsonArray();
        foreach (var reminder in reminders)
        {
            var item = new JsonObject { ["kind"] = reminder.Kind == ReminderKind.Plan ? "plan" : "wrap" };
            if (reminder.At is { } at)
            {
                if (!IsClockTime(at)) throw new ConfigValidationException("reminders", $"'{at}' is not a time of day");
                item["at"] = at;
            }
            if (reminder.After is { } after) item["after"] = after;
            array.Add(item);
        }
        return array;
    }

    /// <summary>
    /// Replaces the wrap-up times and leaves the plan reminder alone. The Mac keeps one list, so the Windows settings
    /// pane edits it through here rather than inventing a second key the Mac would reject.
    /// </summary>
    private static void ApplyWrapTimes(JsonObject root, IReadOnlyList<string> wrapTimes)
    {
        var kept = new JsonArray();
        if (root["reminders"] is JsonArray existing)
            foreach (var item in existing.OfType<JsonObject>())
                if (item["kind"]?.GetValue<string>() != "wrap")
                    kept.Add(item.DeepClone());
        foreach (var time in wrapTimes)
            kept.Add(new JsonObject { ["kind"] = "wrap", ["at"] = time });
        root["reminders"] = kept;
    }

    private static string SoundName(SoundLevel level) => level switch
    {
        SoundLevel.Off => "off",
        SoundLevel.Full => "full",
        _ => "subtle",
    };

    private static (int Hour, int Minute) ParseBoundary(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return (4, 0);
        var parts = value.Split(':');
        if (parts.Length != 2 || !int.TryParse(parts[0], out var hour) || !int.TryParse(parts[1], out var minute))
            return (4, 0);
        return (hour, minute);
    }

    private static bool IsClockTime(string value) =>
        Regex.IsMatch(value, "^([01][0-9]|2[0-3]):[0-5][0-9]$");

    private static bool IsValidPattern(string pattern)
    {
        if (string.IsNullOrEmpty(pattern)) return false;
        try
        {
            _ = new Regex(pattern);
            return true;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    private static int? ParseEveryMinutes(string? every)
    {
        if (string.IsNullOrWhiteSpace(every) || every.Length < 2) return null;
        var unit = every[^1];
        if (!int.TryParse(every[..^1], out var value) || value <= 0) return null;
        return unit switch
        {
            'm' => value,
            'h' => value * 60,
            'd' => value * 1440,
            _ => null,
        };
    }
}
