namespace Cadence.DesignSystem.Settings;

/// <summary>
/// The Capture pane (the Mac's <c>SettingsRows.capture</c>): the three shortcuts, then two rows that are stated rather than
/// offered, because this build does not let anyone change them.
///
/// "Mark entries added after wrap-up" is a switch that is on and disabled, as on the Mac: the mark is not optional, because a
/// proof that did not say which entries arrived late would be a proof that hid something. "Default kind" is a value: a line
/// that names no kind of work is a note, which is the core's own default (CaptureParser.swift, <c>let kind = lexKind ??
/// nounKind ?? .note</c>), not a choice this pane invented.
/// </summary>
public static class CapturePane
{
    public const string AfterWrapUpTitle = "Mark entries added after wrap-up";

    public const string AfterWrapUpDetail = "Always on, so your proof stays honest.";

    public const string DefaultKindTitle = "Default kind";

    public const string DefaultKindDetail = "When a line names no kind of work.";

    /// <summary>The kind the core gives a line that names none, in the word this pane shows.</summary>
    public const string DefaultKind = "Note";

    public const string RecorderHint = "Press a shortcut to record a new one. Escape leaves it as it was.";

    /// <summary>The pane: the shortcuts, then the two stated rows, then the recorder's own sentence.</summary>
    public static IReadOnlyList<SettingsRow> Rows(IReadOnlyList<SettingsHotkeyRow> hotkeys)
    {
        ArgumentNullException.ThrowIfNull(hotkeys);

        return
        [
            .. hotkeys,
            new SettingsToggleRow("afterWrapUp", AfterWrapUpTitle, AfterWrapUpDetail, IsOn: true, Enabled: false),
            new SettingsValueRow("defaultKind", DefaultKindTitle, DefaultKindDetail, DefaultKind),
            new SettingsHintRow(RecorderHint),
        ];
    }
}
