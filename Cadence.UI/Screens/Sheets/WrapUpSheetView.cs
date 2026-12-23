using Cadence.Contracts;
using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Geometry;
using Cadence.DesignSystem.Sheets;
using Cadence.DesignSystem.Type;
using Cadence.UI.DesignSystem;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using TaskStatus = Cadence.Contracts.TaskStatus;

namespace Cadence.UI.Screens.Sheets;

/// <summary>
/// The wrap-up sheet (docs/SPEC.md sections 4.5 and 4.8): one question at a time in one sheet with a step bar. Each open
/// task gets Done, Move to tomorrow with its reason, or Drop it; then the tiles; then ready to close with the stand-up and
/// the seal. "Not yet" closes at any step and keeps the answers, because every answer was written as it was given.
/// <para>
/// The Mac's <c>Sheets/WrapUpSheet.swift</c>. The sheet drives the flow and the flow drives the writer, so this class owns no
/// state of its own beyond the note being typed.
/// </para>
/// </summary>
public sealed class WrapUpSheetView : UserControl
{
    private readonly WrapUpFlow _flow;
    private readonly StackPanel _body = new() { Spacing = 0 };
    private readonly Border _frame;
    private WrapUpSignal? _noteFor;
    private string _noteDraft = string.Empty;

    private static CadenceTheme Theme => CadenceTheme.Current;

    public WrapUpSheetView(WrapUpFlow flow, IWrapUpWriter? writer = null)
    {
        _flow = flow ?? throw new ArgumentNullException(nameof(flow));
        Writer = writer;

        _frame = new Border
        {
            Width = SheetLayout.Width,
            CornerRadius = new CornerRadius(SheetLayout.Radius),
            Background = Theme.ReduceTransparency ? Theme.Brush(CadenceColor.Panel) : Theme.Brush(CadenceColor.Card),
            Padding = new Thickness(SheetLayout.Padding),
            HorizontalAlignment = HorizontalAlignment.Left,
            Child = _body,
        };
        Content = _frame;

        Refresh();
    }

    /// <summary>What the flow writes through. Without one the sheet draws but its buttons do nothing.</summary>
    public IWrapUpWriter? Writer { get; set; }

    /// <summary>Not yet, or the seal has landed and the sheet is done: the host closes it.</summary>
    public event Action? Closed;

    /// <summary>The stand-up as it reads now, without a witness code. Reads only; the seal adds the code.</summary>
    public Func<DateOnly, Task<string?>>? Preview { get; set; }

    /// <summary>
    /// Discreet mode. The stand-up is made of the day's titles, so it is said to be hidden rather than drawn back
    /// (WrapUpSheet.swift:603-614).
    /// </summary>
    public bool DiscreetMode
    {
        get => _discreetMode;
        set
        {
            if (_discreetMode == value) return;
            _discreetMode = value;
            // The mode decides what is drawn, so setting it after the sheet is built has to redraw: the app can turn discreet
            // mode on while a sheet is open, and a property that only stores the value leaves the old words on screen.
            Refresh();
        }
    }

    private bool _discreetMode;

    /// <summary>
    /// Whether Tempo is drawn in the sealing moment. It is on in Settings and not discreet, as it is on the page: the sheet
    /// keeps the same rule rather than deciding again (SealingView.swift:12-28, AppState.swift:66).
    /// </summary>
    public bool ShowsTempo { get; set; } = true;

    /// <summary>The stand-up with its code, when the seal asked for one and returned it.</summary>
    public Action<string>? Copy { get; set; }

    /// <summary>
    /// How a task's title is shown, so discreet mode can say "Task 1". The host supplies it; the sheet never decides what
    /// may be read aloud.
    /// </summary>
    public Func<string, int, string> Title { get; set; } = (title, _) => title;

    /// <summary>Redraws the sheet from the flow's current step.</summary>
    public void Refresh()
    {
        _body.Children.Clear();
        _body.Children.Add(StepBar());

        switch (_flow.Step.Kind)
        {
            case WrapUpStepKind.Task: TaskStep(); break;
            case WrapUpStepKind.Reason: ReasonStep(); break;
            case WrapUpStepKind.Signals: SignalsStep(); break;
            default: ReadyStep(); break;
        }
    }

    private FrameworkElement StepBar()
    {
        var bar = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = CadenceSpace.S4,
            Margin = new Thickness(0, 0, 0, CadenceSpace.S12),
        };

        for (var index = 0; index < _flow.StepCount; index++)
        {
            var done = index < _flow.StepIndex;
            var current = index == _flow.StepIndex;
            var barSegment = new Border
            {
                Height = SheetLayout.StepBar,
                Width = 24,
                CornerRadius = new CornerRadius(SheetLayout.StepBar / 2),
                Background = current
                    ? Theme.Brush(CadenceColor.Ink)
                    : done
                        ? Theme.Brush(CadenceColor.Ink3)
                        : Theme.Tint(CadenceColor.Ink, SheetLayout.StepOff),
            };
            bar.Children.Add(barSegment);
        }

        return bar;
    }

    private void TaskStep()
    {
        Kicker(_flow.TaskKicker);
        TitleBlock(Title(_flow.Current?.Title ?? string.Empty, _flow.StepIndex));
        Lead("How did this one go?");
        if (_flow.MergedNote is { } merged) Lead(merged, CadenceColor.Ink2);

        var choices = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = CadenceSpace.S8,
            Margin = new Thickness(0, CadenceSpace.S12, 0, 0),
        };

        choices.Children.Add(Choice("Done", "D", primary: true, () => _ = Answer(WrapUpAnswer.Done)));
        choices.Children.Add(Choice(_flow.MoveLabel, "M", primary: false, MoveToReason));
        choices.Children.Add(Choice("Drop it", "X", primary: false, () => _ = Answer(WrapUpAnswer.Dropped)));

        _body.Children.Add(choices);
        _body.Children.Add(Footer(null));
    }

    private void ReasonStep()
    {
        Kicker(_flow.MoveLabel);
        TitleBlock(Title(_flow.Current?.Title ?? string.Empty, _flow.StepIndex));
        Lead(WrapUpFlow.ReasonPrompt);

        var chips = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = CadenceSpace.S8,
            Margin = new Thickness(0, CadenceSpace.S12, 0, 0),
        };

        foreach (var reason in Enum.GetValues<SlipReason>())
        {
            var chosen = reason;
            chips.Children.Add(Choice(ReasonLabel(chosen), null, primary: false, () => _ = Answer(WrapUpAnswer.Moved(chosen))));
        }

        _body.Children.Add(chips);
        _body.Children.Add(Footer(null));
    }

    private static string ReasonLabel(SlipReason reason) => reason switch
    {
        SlipReason.Reprioritised => "Reprioritised",
        SlipReason.Blocked => "Blocked",
        SlipReason.TooBig => "Too big",
        SlipReason.WaitingOnSomeone => "Waiting on someone",
        _ => reason.ToString(),
    };

    private void SignalsStep()
    {
        Kicker("Anything else today?");
        TitleBlock("Tap what happened.");
        Lead("Tap to count, and press and hold to add a note.");

        var grid = new Grid
        {
            ColumnSpacing = CadenceSpace.S8,
            RowSpacing = CadenceSpace.S8,
            Margin = new Thickness(0, CadenceSpace.S12, 0, 0),
        };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var index = 0;
        foreach (var signal in WrapUpSignals.All)
        {
            var tile = SignalTile(signal);
            Grid.SetColumn(tile, index % 2);
            Grid.SetRow(tile, index / 2);
            grid.Children.Add(tile);
            index++;
        }

        _body.Children.Add(grid);

        if (_noteFor is { } noting) _body.Children.Add(NoteField(noting));

        var primary = Choice("Continue", "Ctrl+Enter", primary: true, () => _ = Continue());
        _body.Children.Add(Footer(primary));
    }

    private FrameworkElement SignalTile(WrapUpSignal signal)
    {
        var grid = new Grid { ColumnSpacing = CadenceSpace.S8 };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var words = Block(SheetType.Choice, WrapUpSignals.Label(signal));
        words.Foreground = Theme.Brush(CadenceColor.Ink);
        words.TextWrapping = TextWrapping.Wrap;
        words.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(words, 0);
        grid.Children.Add(words);

        var count = Block(SheetType.TileCount, _flow.CountText(signal));
        count.Foreground = Theme.Brush(CadenceColor.Ink2);
        count.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(count, 1);
        grid.Children.Add(count);

        var tile = new Border
        {
            Height = SheetLayout.TileHeight + CadenceSpace.S12,
            CornerRadius = new CornerRadius(CadenceRadius.Control),
            Background = Theme.Brush(CadenceColor.Track),
            Padding = new Thickness(CadenceSpace.S12, 0, CadenceSpace.S12, 0),
            Child = grid,
        };

        // A tap counts; a press held for half a second opens the tile's note instead, which is the Mac's split
        // (WrapUpSheet.swift:645-700, holdToNote). The hold cancels the tap that would otherwise follow the release, so a
        // note never arrives with an extra count beside it.
        var hold = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        var held = false;
        hold.Tick += (_, _) =>
        {
            hold.Stop();
            held = true;
            _noteFor = signal;
            _noteDraft = string.Empty;
            Refresh();
        };
        tile.PointerPressed += (_, _) =>
        {
            held = false;
            hold.Start();
        };
        tile.PointerReleased += (_, _) => hold.Stop();
        tile.PointerExited += (_, _) => hold.Stop();
        tile.PointerCaptureLost += (_, _) => hold.Stop();
        tile.Tapped += (_, _) =>
        {
            hold.Stop();
            if (held)
            {
                held = false;
                return;
            }

            _flow.Tap(signal);
            Refresh();
        };

        AutomationProperties.SetName(tile, $"{WrapUpSignals.Label(signal)}, {_flow.CountText(signal)}");
        return tile;
    }

    private FrameworkElement NoteField(WrapUpSignal signal)
    {
        // Not CadenceField.Dress: this field sits inside the bordered row below, which owns the track, so the field stays
        // transparent. The exception is written down on CadenceField itself so the next person does not "fix" it.
        var field = new TextBox
        {
            PlaceholderText = "Add a one-line note",
            Text = _noteDraft,
            Background = new SolidColorBrush(Microsoft.UI.Colors.Transparent),
            BorderThickness = new Thickness(0),
            Padding = new Thickness(0),
            FontFamily = new FontFamily(CadenceTypeface.Current.FamilyFor(Face.Text)),
            FontSize = CadenceType.Body.Size,
            VerticalAlignment = VerticalAlignment.Center,
        };
        // The note field takes focus as it appears, so a held tile is ready to type into (WrapUpSheet.swift:645-700).
        field.Loaded += (_, _) => field.Focus(FocusState.Programmatic);
        field.TextChanged += (_, _) => _noteDraft = field.Text;
        field.KeyDown += (_, args) =>
        {
            if (args.Key != Windows.System.VirtualKey.Enter) return;
            args.Handled = true;
            SaveNote();
            Refresh();
        };

        var label = Block(CadenceType.Comparison, WrapUpSignals.Label(signal));
        label.Foreground = Theme.Brush(CadenceColor.Ink3);
        label.VerticalAlignment = VerticalAlignment.Center;

        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = CadenceSpace.S8 };
        row.Children.Add(label);
        row.Children.Add(field);

        return new Border
        {
            Height = CadenceSize.ControlPrimary,
            CornerRadius = new CornerRadius(CadenceRadius.Control),
            Background = Theme.Brush(CadenceColor.Track),
            Padding = new Thickness(CadenceSpace.S12, 0, CadenceSpace.S12, 0),
            Margin = new Thickness(0, CadenceSpace.S8, 0, 0),
            Child = row,
        };
    }

    private void ReadyStep()
    {
        Kicker(_flow.ReadyKicker);
        TitleBlock(_flow.Closing);

        if (_flow.Day.IsYesterday) Lead(WrapUpFlow.LateSeal, CadenceColor.Ink2);

        if (!_flow.Day.IsYesterday && _flow.Preview is { Length: > 0 } preview)
        {
            Lead(WrapUpFlow.StandupLead, CadenceColor.Ink2);
            var standup = Block(CadenceType.Body, DiscreetMode ? WrapUpFlow.StandupHidden : preview);
            standup.Foreground = Theme.Brush(CadenceColor.Ink);
            standup.TextWrapping = TextWrapping.Wrap;
            standup.Margin = new Thickness(0, CadenceSpace.S8, 0, 0);
            _body.Children.Add(standup);
            if (!DiscreetMode) Lead(WrapUpFlow.CopyHint, CadenceColor.Ink3);
        }

        var primary = Choice(_flow.SealLabel, "Ctrl+Enter", primary: true, () => _ = Seal(copy: !_flow.Day.IsYesterday));
        _body.Children.Add(Footer(primary));
    }

    private FrameworkElement Footer(FrameworkElement? primary)
    {
        var grid = new Grid { ColumnSpacing = CadenceSpace.S8, Margin = new Thickness(0, CadenceSpace.S24, 0, 0) };
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var notYet = Choice("Not yet", null, primary: false, () => Closed?.Invoke());
        Grid.SetColumn(notYet, 0);
        grid.Children.Add(notYet);

        if (primary is not null)
        {
            Grid.SetColumn(primary, 1);
            grid.Children.Add(primary);
        }

        return grid;
    }

    private async Task Answer(WrapUpAnswer answer)
    {
        if (Writer is not { } writer) return;
        if (await _flow.AnswerAsync(answer, writer)) Refresh();
    }

    private void MoveToReason()
    {
        _flow.Move();
        Refresh();
    }

    private async Task Continue()
    {
        SaveNote();
        if (Writer is not { } writer) return;
        if (await _flow.ContinueFromSignalsAsync(writer))
        {
            await LoadPreview();
            Refresh();
        }
    }

    private async Task Seal(bool copy)
    {
        if (Writer is not { } writer) return;
        var result = await _flow.SealAsync(copy, writer);
        if (result is null) return;

        if (copy && result.Standup is { } standup) Copy?.Invoke(standup);
        Sealing();
    }

    /// <summary>
    /// The moment the seal lands (docs/SPEC.md 4.5, 5.3, 5.7): the sealed world sweeps up over the sheet from its bottom
    /// edge, and the sheet closes itself when the moment is over. Reduce Motion shows the end state and holds it for the same
    /// beat, so the words can still be read (SealingView.swift:47-56).
    /// </summary>
    private void Sealing()
    {
        var tempo = ShowsTempo ? Cadence.UI.Components.TempoView.For(SealingView.TempoPose, Theme.IsDark) : null;
        var moment = new SealingView(tempo: tempo);
        // The sheet keeps the height it had, so the sweep covers the ground the person was just reading rather than a
        // shorter box that appears under it.
        var height = _frame.ActualHeight;
        var host = new Grid { Padding = new Thickness(SheetLayout.Padding) };
        if (height > 0) host.Height = height;
        host.Children.Add(moment);

        moment.Finished += () => Closed?.Invoke();
        _frame.Padding = new Thickness(0);
        _frame.Child = host;
    }

    private async Task LoadPreview()
    {
        if (_flow.Day.IsYesterday || Preview is null || _flow.Preview is not null) return;
        _flow.Preview = await Preview(_flow.Day.Date);
    }

    private void SaveNote()
    {
        if (_noteFor is not { } signal) return;
        _flow.SetNote(_noteDraft, signal);
        _noteFor = null;
        _noteDraft = string.Empty;
    }

    // MARK: parts

    private void Kicker(string text)
    {
        var kicker = Block(CadenceType.Label, text);
        kicker.Foreground = Theme.Brush(CadenceColor.Ink3);
        _body.Children.Add(kicker);
    }

    private void TitleBlock(string text)
    {
        var title = Block(CadenceType.Section, text);
        title.Foreground = Theme.Brush(CadenceColor.Ink);
        title.TextWrapping = TextWrapping.Wrap;
        title.Margin = new Thickness(0, CadenceSpace.S4, 0, CadenceSpace.S8);
        AutomationProperties.SetHeadingLevel(title, AutomationHeadingLevel.Level2);
        _body.Children.Add(title);
    }

    private void Lead(string text, ColorToken? colour = null)
    {
        var lead = Block(CadenceType.Body, text);
        lead.Foreground = Theme.Brush(colour ?? CadenceColor.Ink2);
        lead.TextWrapping = TextWrapping.Wrap;
        _body.Children.Add(lead);
    }

    private Button Choice(string label, string? keys, bool primary, Action onClick)
    {
        var content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = CadenceSpace.S4, VerticalAlignment = VerticalAlignment.Center };
        var text = Block(primary ? SheetType.Button : SheetType.Choice, label);
        text.Foreground = Theme.Brush(primary ? CadenceColor.Canvas : CadenceColor.Ink);
        text.VerticalAlignment = VerticalAlignment.Center;
        content.Children.Add(text);

        if (keys is not null)
        {
            var cap = Block(SheetType.Key, keys);
            cap.Foreground = Theme.Brush(primary ? CadenceColor.Canvas : CadenceColor.Ink3);
            cap.VerticalAlignment = VerticalAlignment.Center;
            content.Children.Add(new Border
            {
                Height = CadenceSize.Ticket,
                CornerRadius = new CornerRadius(CadenceRadius.Small),
                Padding = new Thickness(CadenceSpace.S6, 0, CadenceSpace.S6, 0),
                Background = primary ? Theme.Tint(CadenceColor.Canvas, 0.22) : Theme.Brush(CadenceColor.Track),
                Child = cap,
            });
        }

        var button = new Button
        {
            Height = primary ? CadenceSize.ControlPrimary : CadenceSize.ControlSecondary,
            CornerRadius = new CornerRadius(primary ? CadenceSize.ControlPrimary / 2 : CadenceRadius.Control),
            Padding = new Thickness(CadenceSpace.S16, 0, CadenceSpace.S8, 0),
            Background = primary ? Theme.Brush(CadenceColor.Ink) : Theme.Brush(CadenceColor.Track),
            BorderThickness = new Thickness(0),
            Content = content,
        };

        button.Click += (_, _) => onClick();
        AutomationProperties.SetName(button, label);
        return button;
    }

    private static TextBlock Block(TypeToken token, string text) => CadenceTypeface.Current.Block(token, text);
}
