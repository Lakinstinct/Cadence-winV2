namespace Cadence.DesignSystem.Type;

/// <summary>
/// Every type role the interface uses: the eleven base tokens of docs/SPEC.md 6.3, and the screen roles the Mac defines
/// in its per-surface style files. Values are copied from those files, not invented.
/// </summary>
public static class CadenceType
{
    /// <summary>The only sizes the app may use.</summary>
    public static readonly IReadOnlyList<double> Scale = [11, 12, 13, 14, 15, 18, 22, 28, 34, 38, 44, 58, 68];

    // Base tokens (Tokens/CadenceType.swift:84-94).
    public static readonly TypeToken NumeralLarge = new("numeral, large", Face.Rounded, 58, 60, 900, -0.03, "84%");
    public static readonly TypeToken Numeral = new("numeral", Face.Rounded, 44, 48, 800, -0.025, "3 of 5");
    public static readonly TypeToken NumeralUnit = new("numeral unit", Face.Rounded, 22, 28, 800, -0.01, "PRs");
    public static readonly TypeToken Answer = new("answer", Face.Rounded, 38, 44, 900, -0.03, "Right in your rhythm.");
    public static readonly TypeToken Section = new("section", Face.Rounded, 28, 32, 900, -0.025, "Steady month");
    public static readonly TypeToken Claim = new("claim", Face.Rounded, 22, 28, 800, -0.018, "PRs merged.");
    public static readonly TypeToken Sentence = new("sentence", Face.Text, 15, 20, 500, 0, "You have merged");
    public static readonly TypeToken Body = new("body", Face.Text, 14, 20, 400, 0, "Ship retry budget for capture path");
    public static readonly TypeToken Comparison = new("comparison", Face.Text, 12, 16, 400, 0, "Usually 1 or 2 a day");
    public static readonly TypeToken Label = new("label, floor", Face.Text, 11, 16, 600, 0.05, "Delivery");
    public static readonly TypeToken Figure = new("figure", Face.Mono, 12, 16, 500, 0, "ACME-482913 · 10:02");

    // Panel (Panel/PanelStyle.swift:8-26).
    public static readonly TypeToken PanelHeadline = new("panel headline", Face.Text, 15, 20, 600, 0, "Right in your rhythm.");
    public static readonly TypeToken PanelRow = new("panel row", Face.Text, 13, 20, 400, 0, "Write the ADR");
    public static readonly TypeToken PanelSmall = new("panel small", Face.Text, 12, 16, 600, 0, "Open Cadence");
    public static readonly TypeToken PanelSmallStrong = new("panel small strong", Face.Text, 12, 16, 700, 0, "Undo");
    public static readonly TypeToken PanelAction = new("panel action", Face.Text, 14, 20, 700, 0, "Plan your day");

    // The Mac does not make new tokens for these two: PanelType.line is the comparison token and PanelType.field the body
    // token. They are named here so the panel reads in the Mac's own words, and they are the same objects, not copies.
    public static readonly TypeToken PanelLine = Comparison;
    public static readonly TypeToken PanelField = Body;

    // PanelType.head is the label token too: "Today's plan" and the count.
    public static readonly TypeToken PanelHead = Label;

    // PanelType.key is the label token: mono is only for tickets, times and hashes, so keys use the label face.
    public static readonly TypeToken PanelKey = Label;

    // Settings and first run (Settings/SettingsStyle.swift:8-36).
    public static readonly TypeToken SettingsNav = new("settings nav", Face.Text, 13, 20, 600, 0, "General");
    public static readonly TypeToken SettingsRow = new("settings row", Face.Text, 14, 20, 500, 0, "Show Tempo");
    public static readonly TypeToken SettingsValue = new("settings value", Face.Text, 14, 20, 600, 0, "FileVault is on");
    public static readonly TypeToken SettingsSource = new("settings source", Face.Text, 14, 20, 600, 0, "GitHub");
    public static readonly TypeToken SettingsState = new("settings state", Face.Text, 12, 16, 600, 0, "Needs approval");
    public static readonly TypeToken SettingsChoice = new("settings choice", Face.Text, 13, 20, 600, 0, "Back up now");
    public static readonly TypeToken SettingsChip = new("settings chip", Face.Text, 12, 16, 600, 0, "17:30");
    public static readonly TypeToken SettingsCode = new("settings code", Face.Mono, 13, 20, 500, 0, "cadence setup claude-code --apply");
    public static readonly TypeToken SettingsProduct = new("settings product", Face.Text, 18, 24, 700, 0, "Cadence 0.1");
    public static readonly TypeToken SettingsButton = new("settings button", Face.Text, 14, 20, 700, 0, "Continue");
    public static readonly TypeToken FirstRunHeadline = new("first run headline", Face.Rounded, 34, 40, 900, -0.03, "Your log lives here.");

    // Proof (Proof/ProofView.swift:36-52).
    /// <summary>A day heading in the Log: the Mac's ListType.dayHead, rounded 15/20 at 800.</summary>
    public static readonly TypeToken ListDay = new("list day", Face.Rounded, 15, 20, 800, 0, "Wed 28 Oct");

    public static readonly TypeToken ProofControl = new("proof control", Face.Text, 13, 20, 600, 0, "Check a file");
    public static readonly TypeToken ProofPrimary = new("proof primary", Face.Text, 14, 20, 700, 0, "Export and check");
    public static readonly TypeToken ProofOnWorld = new("proof on world", Face.Text, 13, 20, 700, 0, "See approved sources");
    public static readonly TypeToken ProofLegend = new("proof legend", Face.Text, 13, 20, 500, 0, "Anyone can check the file");
    public static readonly TypeToken ProofOrigin = new("proof origin", Face.Text, 11, 16, 600, 0, "collected");

    // Insights (Insights/InsightsView.swift:9-14).
    public static readonly TypeToken InsightsUnit = new("insights unit", Face.Rounded, 28, 32, 800, -0.01, "%");
    public static readonly TypeToken InsightsSegment = new("insights segment", Face.Text, 13, 20, 600, 0, "Month");
    public static readonly TypeToken InsightsTwin = new("insights twin", Face.Text, 12, 16, 600, 0, "Show table");

    // Charts (Charts/ChartSupport.swift:57-79).
    public static readonly TypeToken ChartValue = new("chart value", Face.Rounded, 13, 20, 800, 0, "86%");
    public static readonly TypeToken ChartInside = new("chart inside", Face.Rounded, 18, 24, 800, 0, "12");
    public static readonly TypeToken ChartLayer = new("chart layer", Face.Rounded, 14, 20, 800, 0, "5");
    public static readonly TypeToken ChartWord = new("chart word", Face.Text, 12, 16, 600, 0, "Self-started");
    public static readonly TypeToken ChartDay = new("chart day", Face.Rounded, 11, 16, 700, 0, "29");
    public static readonly TypeToken ChartAxis = new("chart axis", Face.Text, 11, 16, 600, 0, "W43");
    public static readonly TypeToken ChartTile = new("chart tile", Face.Rounded, 28, 32, 900, -0.025, "19");
    public static readonly TypeToken TableCell = new("table cell", Face.Text, 13, 20, 400, 0, "14 of 18");
    public static readonly TypeToken BandLabel = new("band label", Face.Text, 12, 16, 600, 0, "Usual day: 5 to 9.");
    public static readonly TypeToken BandToday = new("band today", Face.Rounded, 13, 16, 800, 0, "Today, 8");

    // Capture (Capture/CaptureBarView.swift:27-33).
    public static readonly TypeToken CaptureField = new("capture field", Face.Text, 18, 24, 500, 0, "");
    public static readonly TypeToken CaptureChip = new("capture chip", Face.Text, 12, 16, 600, 0, "");
    public static readonly TypeToken CaptureChipKey = new("capture chip key", Face.Text, 11, 16, 500, 0, "");
    public static readonly TypeToken CaptureStatus = new("capture status", Face.Text, 13, 20, 600, 0, "");
    public static readonly TypeToken CaptureStatusBody = new("capture status body", Face.Text, 13, 20, 500, 0, "");
    public static readonly TypeToken CaptureKey = new("capture key", Face.Text, 11, 16, 600, 0, "");

    public static readonly IReadOnlyList<TypeToken> Base =
        [NumeralLarge, Numeral, NumeralUnit, Answer, Section, Claim, Sentence, Body, Comparison, Label, Figure];

    public static readonly IReadOnlyList<TypeToken> Roles =
    [
        PanelHeadline, PanelRow, PanelSmall, PanelSmallStrong, PanelAction,
        SettingsNav, SettingsRow, SettingsValue, SettingsSource, SettingsState, SettingsChoice, SettingsChip,
        SettingsCode, SettingsProduct, SettingsButton, FirstRunHeadline,
        ProofControl, ProofPrimary, ProofOnWorld, ProofLegend, ProofOrigin,
        InsightsUnit, InsightsSegment, InsightsTwin,
        ChartValue, ChartInside, ChartLayer, ChartWord, ChartDay, ChartAxis, ChartTile, TableCell, BandLabel, BandToday,
        CaptureField, CaptureChip, CaptureChipKey, CaptureStatus, CaptureStatusBody, CaptureKey,
    ];

    public static readonly IReadOnlyList<TypeToken> All = [.. Base, .. Roles];
}
