namespace Cadence.DesignSystem.Layout;

/// <summary>The three designed widths and the compact layout (docs/SPEC.md 4.6).</summary>
public enum TodayWidth { Wide, Narrow, Compact }

/// <summary>Today's fixed geometry, from the approved prototype, named once so no view carries a bare number.</summary>
public static class TodayGeometry
{
    public static TodayWidth WidthOf(double windowWidth)
    {
        if (windowWidth < 480) return TodayWidth.Compact;
        return windowWidth <= StackWidth ? TodayWidth.Narrow : TodayWidth.Wide;
    }

    /// <summary>At or below this window width the cards stack.</summary>
    public const double StackWidth = 800;
    public const int Columns = 12;
    public const double Gap = 12;

    // The hero.
    public const double HeroTop = 16;
    public const double HeroSide = 24;
    public const double HeroSideCompact = 16;
    public const double HeroMinHeight = 212;
    public const double HeadlineMargin = 4;
    public const double EmptyChart = 48;
    public const double SentenceMaxWidth = 544;
    public const double TempoWide = 150;
    public const double TempoNarrow = 96;
    public const double TempoTop = 8;
    public const double TempoTrailingWide = 112;
    public const double TempoTrailingNarrow = 16;

    // The forest world's sky.
    public const int Stars = 18;
    public const double StarSize = 3;
    public const double StarOpacity = 0.7;
    public const double StarField = 0.44;

    // The band.
    public const double BandHeight = 148;
    public const double BandLegend = 28;
    public const double BandHeaderGap = 8;
    public const double BandInset = 8;
    public const double BandTopInset = 12;
    public const double BandFloor = 2.5;
    public const double BandCeiling = 11.0;
    public const double BandHeadroom = 0.5;
    public static readonly int[] BandTicks = [4, 8, 12];
    public const double BandTickInset = 5;
    public const double BandTickOpacity = 0.9;
    public const double BandLine = 2.2;
    public const double Dot = 12;
    public const double DotStroke = 2;
    public const double TodayMark = 20;
    public const double TodayStroke = 4;
    public const double PendingMark = 16;
    public const double PendingStroke = 2.5;
    public static readonly double[] Dash = [4, 3];
    public const double BracketWidth = 6;
    public const double BracketOpacity = 0.38;
    public const double TodayLabelTrailing = 28;
    public const double TodayLabelRise = 36;
    public const double TodayLabelPad = 4;

    // Learning dots.
    public const double LearnDot = 22;
    public const double LearnRing = 2;

    // Cards.
    public const double CardPadding = 16;
    public const double FailurePaddingV = 20;
    public const double FailurePaddingH = 24;
    public const double Pebble = 12;
    public const double PebbleDash = 1.5;
    public const double Tick = 20;
    public const double TickStroke = 2;
    public const double FocusRing = 2;
    public const double FocusGap = 4;
    public const double FamilyDot = 9;
    public const int BlockColumns = 8;
    public const double BlockRadius = 4;
    public const double SpanBar = 16;
    public const double SpanStart = 0.07;
    public const double SpanMax = 0.84;
    public const double TimeColumn = 40;
    public const double LateTint = 0.18;
    public const double DroppedTint = 0.30;
    public const double FieldButtonTint = 0.10;
    public const double OnWorldTint = 0.14;
    public const int FoundShown = 5;

    /// <summary>The width of <paramref name="span"/> of twelve columns inside <paramref name="contentWidth"/>.</summary>
    public static double SpanWidth(double contentWidth, int span)
    {
        var unit = (contentWidth - Gap * (Columns - 1)) / Columns;
        return unit * span + Gap * (span - 1);
    }
}
