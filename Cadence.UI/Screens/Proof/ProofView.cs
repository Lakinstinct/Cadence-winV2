using Cadence.Contracts;
using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Geometry;
using Cadence.DesignSystem.Type;
using Cadence.UI.Components;
using Cadence.UI.DesignSystem;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.UI;

namespace Cadence.UI.Screens.Proof;

/// <summary>Which days a proof covers. The Mac's <c>ProofPreset</c>, in the same order.</summary>
public enum ProofPreset { Week, Month, Cycle, Custom }

/// <summary>
/// Proof (the Mac's <c>Proof/</c> and <c>Window/ProofSection.swift</c>): the four cards of the approved prototype -
/// Coverage, What your manager sees, Codes you copied, What leaves this Mac - then Export and check, and Check a file.
///
/// Every figure comes from the core. Coverage, the sealed workdays and the planned-done share are read from the proof file
/// the core builds in memory, so what the cards say is what the export will say; the witness codes come from the ledger.
/// This view draws them and never counts anything for itself.
/// </summary>
public sealed class ProofView : UserControl
{
    private readonly TextBlock _kicker;
    private readonly TextBlock _title;
    private readonly CadenceButton _check;
    private readonly Grid _cards = new() { ColumnSpacing = CadenceSpace.S16, RowSpacing = CadenceSpace.S16 };
    private readonly TextBlock _notice;

    private readonly StackPanel _coverageBody = new() { Spacing = 0 };
    private readonly StackPanel _managerBody = new() { Spacing = 0 };
    private readonly StackPanel _codesBody = new() { Spacing = 0 };
    private readonly StackPanel _leavesBody = new() { Spacing = 0 };
    private readonly StackPanel _outcomeHost = new() { Spacing = 0 };

    private readonly Dictionary<ProofPreset, CadenceButton> _presets = [];
    private readonly StackPanel _preview = new() { Spacing = 0 };
    private readonly StackPanel _codeRows = new() { Spacing = 0 };
    private readonly TextBlock _coverageLine;
    private readonly TextBlock _sealedLine;
    private readonly TextBlock _codesLine;
    private readonly TextBlock _sourcesLine;
    private readonly TextBlock _sealedFigure;
    private readonly TextBlock _planFigure;
    private readonly CadenceButton _export;
    private CadenceSurface _coverageCard = null!;
    private CadenceSurface _managerCard = null!;
    private CadenceSurface _codesCard = null!;
    private CadenceSurface _leavesCard = null!;
    private bool _twoColumns = true;

    public ProofView()
    {
        _kicker = Block(CadenceType.Label, "PROOF", CadenceColor.Ink3);
        _title = Block(CadenceType.Section, "Your month, ready to hand over.", CadenceColor.Ink);
        _title.TextTrimming = TextTrimming.CharacterEllipsis;

        _check = new CadenceButton { Kind = ButtonKind.Quiet, Label = "Check a file", Height = CadenceSize.ControlSecondary };
        _check.Click += (_, _) => CheckFileRequested?.Invoke();

        _notice = Block(CadenceType.Body, "", CadenceColor.Warn);
        _notice.TextWrapping = TextWrapping.Wrap;
        _notice.Visibility = Visibility.Collapsed;

        // The head: the label and its control on the first line, the title on the second, as every section head is.
        var headTop = new Grid();
        headTop.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        headTop.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Grid.SetColumn(_kicker, 0);
        headTop.Children.Add(_kicker);
        Grid.SetColumn(_check, 1);
        headTop.Children.Add(_check);

        _coverageLine = Block(CadenceType.Comparison, "-", CadenceColor.Ink3);
        _sealedLine = Block(CadenceType.Comparison, "-", CadenceColor.Ink3);
        _codesLine = Block(CadenceType.Sentence, "-", CadenceColor.Ink);
        _sourcesLine = Block(CadenceType.ProofLegend, "", CadenceColor.Ink);
        _sealedFigure = Block(CadenceType.Numeral, "-", CadenceColor.Ink);
        _planFigure = Block(CadenceType.Numeral, "-", CadenceColor.Ink);

        _export = new CadenceButton { Kind = ButtonKind.Primary, Label = "Export and check", Height = CadenceSize.ControlPrimary };
        _export.Click += (_, _) => ExportRequested?.Invoke();

        BuildCoverage();
        BuildManager();
        BuildCodes();
        BuildLeaves();

        _cards.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        _cards.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        _cards.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _cards.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        // Built once and re-gridded on a width change: a card's body can have only one parent, so rebuilding the cards
        // would re-parent the same panels and throw.
        _coverageCard = Card("Coverage", _coverageBody);
        _managerCard = Card("What your manager sees", _managerBody);
        var copyCodes = new CadenceButton { Kind = ButtonKind.Quiet, Label = "Copy codes" };
        copyCodes.Click += (_, _) => CopyCodesRequested?.Invoke(this, EventArgs.Empty);
        _codesCard = Card("Codes you copied", _codesBody, copyCodes);
        _leavesCard = Card("What leaves this Mac", _leavesBody);
        AddCard(_coverageCard, 0, 0);
        AddCard(_managerCard, 0, 1);
        AddCard(_codesCard, 1, 0);
        AddCard(_leavesCard, 1, 1);

        var column = new StackPanel { Spacing = CadenceSpace.S16 };
        column.Children.Add(headTop);
        column.Children.Add(_title);
        column.Children.Add(_notice);
        column.Children.Add(_cards);
        Content = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Padding = new Thickness(CadenceSpace.WindowContent),
            Content = column,
        };

        SizeChanged += (_, e) => Reflow(e.NewSize.Width);
    }

    /// <summary>Raised when a range preset is chosen.</summary>
    public event Action<ProofPreset>? PresetChosen;

    /// <summary>Raised when Export and check is pressed.</summary>
    public event Action? ExportRequested;

    /// <summary>Raised when Check a file is pressed.</summary>
    public event Action? CheckFileRequested;

    /// <summary>Raised when "See approved sources" is pressed.</summary>
    public event Action? SeeSourcesRequested;

    /// <summary>The range that is showing, for the export.</summary>
    public ProofPreset Preset { get; private set; } = ProofPreset.Month;

    /// <summary>Draws the four cards from the core's answer.</summary>
    public void Show(ProofCoverageDto coverage, IReadOnlyList<WitnessDto> witnesses)
    {
        ArgumentNullException.ThrowIfNull(coverage);
        ArgumentNullException.ThrowIfNull(witnesses);

        _notice.Visibility = Visibility.Collapsed;
        _title.Text = Title(coverage.Range);

        _sealedFigure.Text = coverage.SealedWorkdays?.ToString() ?? "-";
        _coverageLine.Text = $"{coverage.Range.Label}. {Count(coverage.Events, "event")}.";
        _planFigure.Text = Percent(coverage.PlanDone, coverage.Planned) is { } percent ? percent.ToString() : "-";
        _sealedLine.Text = coverage.SealedWorkdays is { } sealedDays && coverage.CountedWorkdays is { } counted
            ? $"Sealed on {sealedDays} of {counted} {(counted == 1 ? "workday" : "workdays")}. Done is self-marked."
            : "Sealed workdays: -. Done is self-marked.";

        // What is included: Core's rules for the file, in the prototype's order. A statement, not a switch.
        Fill(_inclusion, [
            ("Task and entry titles, ticket keys and links", Count(coverage.WithTitles, "item")),
            ("Notes and digest entries, title kept back", Count(coverage.AsDigests, "item")),
            ("Entries you excluded, hashes only", Count(coverage.AsHashes, "item")),
            ("Private notes and reasons", "Hashes only"),
            ("AI sessions and usage", "Included"),
        ]);

        _preview.Children.Clear();
        foreach (var item in coverage.Preview)
        {
            _preview.Children.Add(PreviewRow(item, _preview.Children.Count));
        }
        if (coverage.Preview.Count == 0)
        {
            _preview.Children.Add(Block(CadenceType.Comparison, "Nothing in this range is listed.", CadenceColor.Ink3));
        }

        _codeRows.Children.Clear();
        var copied = witnesses.Count;
        _codesLine.Text = copied == 0
            ? "No day in this range has a code you copied into a stand-up yet."
            : $"{copied} {(copied == 1 ? "code" : "codes")} from this range went into a stand-up. Those can be checked against that message.";
        foreach (var witness in witnesses.Take(4))
        {
            _codeRows.Children.Add(CodeRow(witness));
        }

        _outcomeHost.Children.Clear();
        _export.IsEnabled = true;
        _check.IsEnabled = true;
    }

    /// <summary>What the section says when the core could not answer.</summary>
    public void ShowFailure(string message)
    {
        _notice.Text = message;
        _notice.Visibility = Visibility.Visible;
        _cards.Visibility = Visibility.Collapsed;
        _export.IsEnabled = false;
        _check.IsEnabled = false;
    }

    /// <summary>The result of Export and check, or of Check a file.</summary>
    public void ShowOutcome(string head, string body, bool passed, string? digest, bool offerExportAgain)
    {
        _outcomeHost.Children.Clear();
        var tone = passed ? CadenceColor.Good : CadenceColor.Warn;
        var stack = new StackPanel { Spacing = CadenceSpace.S4 };
        stack.Children.Add(Block(CadenceType.ProofControl, head, tone));
        var detail = Block(CadenceType.ProofControl, body, tone);
        detail.TextWrapping = TextWrapping.Wrap;
        stack.Children.Add(detail);
        if (passed && digest is { Length: >= 16 })
        {
            stack.Children.Add(Block(CadenceType.Figure, $"SHA-256 {digest[..8]} {digest[8..16]}", tone));
        }
        if (!passed && offerExportAgain)
        {
            var again = new CadenceButton { Kind = ButtonKind.Quiet, Label = "Export again", Height = CadenceSize.ControlSecondary };
            again.Click += (_, _) => ExportRequested?.Invoke();
            stack.Children.Add(again);
        }

        var toneBrush = CadenceTheme.Current.Brush(tone).Color;
        _outcomeHost.Children.Add(new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(33, toneBrush.R, toneBrush.G, toneBrush.B)),
            CornerRadius = new CornerRadius(CadenceRadius.Control),
            Padding = new Thickness(CadenceSpace.S12, CadenceSpace.S8, CadenceSpace.S12, CadenceSpace.S8),
            Child = stack,
        });
    }

    /// <summary>Marks the range preset that is showing.</summary>
    public void Select(ProofPreset preset)
    {
        Preset = preset;
        foreach (var (key, button) in _presets)
        {
            button.Kind = key == preset ? ButtonKind.Secondary : ButtonKind.Quiet;
        }
    }

    // ---- Cards -----------------------------------------------------------------------------------------------------

    private void BuildCoverage()
    {
        _coverageBody.Children.Add(Block(CadenceType.Sentence, "This file covers", CadenceColor.Ink));
        var figureRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = CadenceSpace.S4 };
        _sealedFigure.VerticalAlignment = VerticalAlignment.Bottom;
        figureRow.Children.Add(_sealedFigure);
        var unit = Block(CadenceType.NumeralUnit, "sealed workdays", CadenceColor.Ink2);
        unit.VerticalAlignment = VerticalAlignment.Bottom;
        unit.Margin = new Thickness(0, 0, 0, CadenceSpace.S6);
        figureRow.Children.Add(unit);
        _coverageBody.Children.Add(figureRow);
        _coverageBody.Children.Add(_coverageLine);

        // The range presets, as the prototype's segmented control.
        var presets = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = CadenceSpace.S4,
            Margin = new Thickness(0, CadenceSpace.S12, 0, CadenceSpace.S12),
        };
        foreach (var preset in new[] { ProofPreset.Week, ProofPreset.Month, ProofPreset.Cycle, ProofPreset.Custom })
        {
            var button = new CadenceButton
            {
                Kind = preset == ProofPreset.Month ? ButtonKind.Secondary : ButtonKind.Quiet,
                Label = PresetName(preset),
                Height = CadenceSize.ControlToolbar,
            };
            button.Click += (_, _) => PresetChosen?.Invoke(preset);
            _presets[preset] = button;
            presets.Children.Add(button);
        }
        _coverageBody.Children.Add(presets);

        _coverageBody.Children.Add(_inclusion);
    }

    private readonly StackPanel _inclusion = new() { Spacing = 0 };

    private void Fill(StackPanel host, (string Label, string? Value)[] rows)
    {
        host.Children.Clear();
        foreach (var (label, value) in rows)
        {
            if (value is null)
            {
                host.Children.Add(Block(CadenceType.Sentence, label, CadenceColor.Ink));
                continue;
            }
            host.Children.Add(InclusionRow(label, value));
        }
    }

    private void BuildManager()
    {
        _managerBody.Children.Add(Block(CadenceType.Sentence, "Planned done on counted days", CadenceColor.Ink));
        var figureRow = new StackPanel { Orientation = Orientation.Horizontal, Spacing = CadenceSpace.S4 };
        _planFigure.VerticalAlignment = VerticalAlignment.Bottom;
        figureRow.Children.Add(_planFigure);
        var unit = Block(CadenceType.NumeralUnit, "%", CadenceColor.Ink2);
        unit.VerticalAlignment = VerticalAlignment.Bottom;
        unit.Margin = new Thickness(0, 0, 0, CadenceSpace.S6);
        figureRow.Children.Add(unit);
        _managerBody.Children.Add(figureRow);
        _managerBody.Children.Add(_sealedLine);

        _preview.Margin = new Thickness(0, CadenceSpace.S8, 0, 0);
        _managerBody.Children.Add(_preview);

        _export.Margin = new Thickness(0, CadenceSpace.S12, 0, 0);
        _export.HorizontalAlignment = HorizontalAlignment.Left;
        _managerBody.Children.Add(_export);
        _outcomeHost.Margin = new Thickness(0, CadenceSpace.S8, 0, 0);
        _managerBody.Children.Add(_outcomeHost);

        // Section 12.4 in one line. It stays on the card in every state.
        var limits = Block(
            CadenceType.Comparison,
            "Shows this log was not changed after sealing. It does not show the work happened.",
            CadenceColor.Ink3);
        limits.TextWrapping = TextWrapping.Wrap;
        limits.Margin = new Thickness(0, CadenceSpace.S8, 0, 0);
        _managerBody.Children.Add(limits);
    }

    private void BuildCodes()
    {
        _codesLine.TextWrapping = TextWrapping.Wrap;
        _codesBody.Children.Add(_codesLine);
        _codeRows.Margin = new Thickness(0, CadenceSpace.S8, 0, 0);
        _codesBody.Children.Add(_codeRows);
    }

    private void BuildLeaves()
    {
        _leavesBody.Children.Add(Block(CadenceType.Sentence, "The app itself makes no network calls.", CadenceColor.Ink));
        var lines = new StackPanel { Spacing = CadenceSpace.S8, Margin = new Thickness(0, CadenceSpace.S8, 0, 0) };
        foreach (var text in new[]
        {
            "Your log is sent nowhere unless you hand over this file.",
            "Anyone can check the file with the open verifier.",
        })
        {
            var line = Block(CadenceType.ProofLegend, text, CadenceColor.Ink);
            line.TextWrapping = TextWrapping.Wrap;
            lines.Children.Add(line);
        }
        _sourcesLine.TextWrapping = TextWrapping.Wrap;
        lines.Children.Add(_sourcesLine);
        _leavesBody.Children.Add(lines);

        var sources = new CadenceButton { Kind = ButtonKind.Quiet, Label = "See approved sources", Height = CadenceSize.ControlSecondary };
        sources.Margin = new Thickness(0, CadenceSpace.S8, 0, 0);
        sources.HorizontalAlignment = HorizontalAlignment.Left;
        sources.Click += (_, _) => SeeSourcesRequested?.Invoke();
        _leavesBody.Children.Add(sources);
    }

    /// <summary>The collectors turned on in config, as the card names them.</summary>
    public void ShowSources(IReadOnlyList<string> sources)
    {
        ArgumentNullException.ThrowIfNull(sources);
        _sourcesLine.Text = sources.Count == 0
            ? "No sources are turned on, so nothing else does either."
            : $"Only sources you approved do: {string.Join(", ", sources)}.";
    }

    // ---- Parts -----------------------------------------------------------------------------------------------------

    private static CadenceSurface Card(string label, StackPanel body, FrameworkElement? action = null)
    {
        var stack = new StackPanel { Spacing = 0 };
        var kicker = Block(CadenceType.Label, label.ToUpperInvariant(), CadenceColor.Ink3);
        kicker.Margin = new Thickness(0, 0, 0, CadenceSpace.S4);
        if (action is null)
        {
            stack.Children.Add(kicker);
        }
        else
        {
            // The card's own action sits beside its label, which is where the Mac puts a card's one button.
            var head = new Grid { ColumnSpacing = CadenceSpace.S8 };
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            head.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            head.Children.Add(kicker);
            Grid.SetColumn(action, 1);
            head.Children.Add(action);
            stack.Children.Add(head);
        }

        stack.Children.Add(body);
        // The surface's content goes in Inner; Content is the ground it paints.
        return new CadenceSurface
        {
            Kind = SurfaceKind.Card,
            InnerPadding = new Thickness(CadenceSpace.S16),
            Inner = stack,
            VerticalAlignment = VerticalAlignment.Stretch,
        };
    }

    private void AddCard(CadenceSurface card, int row, int column)
    {
        card.HorizontalAlignment = HorizontalAlignment.Stretch;
        card.VerticalAlignment = VerticalAlignment.Stretch;
        Grid.SetRow(card, row);
        Grid.SetColumn(card, column);
        _cards.Children.Add(card);
    }

    /// <summary>Below the prototype's 800, the cards stack in one column.</summary>
    private void Reflow(double width)
    {
        var two = width >= 800;
        if (two == _twoColumns && _cards.Children.Count == 4) return;
        _twoColumns = two;
        _cards.Children.Clear();
        var cards = new[] { _coverageCard, _managerCard, _codesCard, _leavesCard };
        for (var i = 0; i < cards.Length; i++)
        {
            AddCard(cards[i], two ? i / 2 : i, two ? i % 2 : 0);
        }
    }

    private static FrameworkElement InclusionRow(string label, string value)
    {
        var grid = new Grid { MinHeight = CadenceSize.SettingsRow, Padding = new Thickness(0, CadenceSpace.S4, 0, CadenceSpace.S4) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        var name = Block(CadenceType.Body, label, CadenceColor.Ink);
        name.TextTrimming = TextTrimming.CharacterEllipsis;
        Grid.SetColumn(name, 0);
        grid.Children.Add(name);
        var amount = Block(CadenceType.ProofControl, value, CadenceColor.Ink2);
        Grid.SetColumn(amount, 1);
        grid.Children.Add(amount);
        return grid;
    }

    /// <summary>One item as the file lists it: time, family dot, title or what is kept back, ticket, origin.</summary>
    /// <summary>
    /// Discreet mode (docs/SPEC.md 6.7, ProofView.swift:1-8): a proof is the screen most likely to be shared, so its item titles
    /// become their place in the list and its ticket keys are not printed at all.
    /// </summary>
    public bool Discreet { get; set; }

    /// <summary>The rules, from the one place the Log, Today and the Inbox use too.</summary>
    private Cadence.DesignSystem.Privacy.Discreet Privacy => new(Discreet);

    private FrameworkElement PreviewRow(ProofPreviewItemDto item, int place)
    {
        var grid = new Grid { MinHeight = CadenceSize.FoundRow, ColumnSpacing = CadenceSpace.S8 };
        for (var i = 0; i < 5; i++) grid.ColumnDefinitions.Add(new ColumnDefinition { Width = i == 2 ? new GridLength(1, GridUnitType.Star) : GridLength.Auto });

        var time = Block(CadenceType.Figure, item.Time ?? "-", CadenceColor.Ink3);
        Grid.SetColumn(time, 0);
        grid.Children.Add(time);

        var dot = new Ellipse
        {
            Width = 8,
            Height = 8,
            Fill = CadenceTheme.Current.Brush(ColourFor(item.Family)),
            VerticalAlignment = VerticalAlignment.Center,
        };
        Grid.SetColumn(dot, 1);
        grid.Children.Add(dot);

        var title = Block(
            CadenceType.Body,
            item.Redacted ? "Title kept back" : Privacy.Title(item.Title ?? "", place),
            item.Redacted ? CadenceColor.Ink2 : CadenceColor.Ink);
        title.TextTrimming = TextTrimming.CharacterEllipsis;
        Grid.SetColumn(title, 2);
        grid.Children.Add(title);

        if (Privacy.Ticket(item.Ticket) is { Length: > 0 } ticket)
        {
            var chip = Block(CadenceType.Figure, ticket, CadenceColor.Ink2);
            chip.Margin = new Thickness(CadenceSpace.S6, 0, CadenceSpace.S6, 0);
            Grid.SetColumn(chip, 3);
            grid.Children.Add(chip);
        }

        var origin = Block(CadenceType.ProofOrigin, item.Origin, CadenceColor.Ink3);
        Grid.SetColumn(origin, 4);
        grid.Children.Add(origin);
        return grid;
    }

    /// <summary>Raised when the codes are to be put on the clipboard. The section owns that, because the clipboard is the host's.</summary>
    public event EventHandler? CopyCodesRequested;

    private static FrameworkElement CodeRow(WitnessDto witness)
    {
        var grid = new Grid { MinHeight = CadenceSize.FoundRow, ColumnSpacing = CadenceSpace.S8 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var day = Block(CadenceType.Body, witness.Day.ToString("ddd d MMM"), CadenceColor.Ink);
        Grid.SetColumn(day, 0);
        grid.Children.Add(day);

        var note = Block(CadenceType.Comparison, $"Copied {witness.At:HH:mm}", CadenceColor.Ink3);
        Grid.SetColumn(note, 1);
        grid.Children.Add(note);

        var code = Block(CadenceType.Figure, witness.Code, CadenceColor.Ink2);
        Grid.SetColumn(code, 2);
        grid.Children.Add(code);
        return grid;
    }

    private static ColorToken ColourFor(string family) => family switch
    {
        "delivery" => CadenceColor.Delivery,
        "review" => CadenceColor.Review,
        "initiative" => CadenceColor.Initiative,
        "ownership" => CadenceColor.Ownership,
        "leadership" => CadenceColor.Leadership,
        "ai" => CadenceColor.Ai,
        _ => CadenceColor.Ink3,
    };

    private static string PresetName(ProofPreset preset) => preset switch
    {
        ProofPreset.Week => "This week",
        ProofPreset.Cycle => "This cycle",
        ProofPreset.Custom => "Custom",
        _ => "This month",
    };

    private static string Title(RangeDto range) => $"{range.Label}, ready to hand over.";

    private static string Count(int n, string one) => $"{n} {(n == 1 ? one : one + "s")}";

    /// <summary>The plan-done share as a whole percent, or nothing when nothing was planned on a counted day.</summary>
    private static int? Percent(int? done, int? planned) =>
        done is { } d && planned is { } p && p > 0 ? (int)Math.Round(d * 100.0 / p) : null;

    private static TextBlock Block(TypeToken token, string text, ColorToken colour)
    {
        var block = CadenceTypeface.Current.Block(token, text);
        block.Foreground = CadenceTheme.Current.Brush(colour);
        return block;
    }
}
