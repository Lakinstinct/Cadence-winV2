using Cadence.Contracts;

namespace Cadence.DesignSystem.Today;

/// <summary>
/// The rhythm band's vertical scale (the Mac's <c>Scale</c> in TodayBandView.swift): where a count sits in a band of a given
/// height. The top is the ceiling or the highest count, whichever is higher, plus a little headroom; the bottom is the floor or
/// the lowest count, whichever is lower, less the same headroom. So a quiet week and a busy week both fill the band rather than
/// one of them drawing flat.
/// </summary>
public sealed class BandScale
{
    /// <summary>The band's floor in items, so a day with nothing logged still has a place (the Mac's <c>bandFloor</c>).</summary>
    public const double Floor = 2.5;

    /// <summary>The band's ceiling in items before a busier day stretches it (the Mac's <c>bandCeiling</c>).</summary>
    public const double Ceiling = 11.0;

    /// <summary>How much room above the top and below the bottom a point keeps.</summary>
    public const double Headroom = 0.5;

    /// <summary>The band's height and its insets, from the Mac's own geometry.</summary>
    public const double Height = 148;
    public const double Inset = 8;
    public const double TopInset = 12;

    /// <summary>The counts the band draws a tick for (the Mac's <c>bandTicks</c>).</summary>
    public static readonly IReadOnlyList<int> Ticks = [4, 8, 12];

    private readonly double _top;
    private readonly double _bottom;

    public BandScale(TodayBandDto band)
    {
        ArgumentNullException.ThrowIfNull(band);
        var values = new List<double>();
        foreach (var point in band.History) values.Add(point.Items);
        if (band.Today is { } today) values.Add(today);

        var highest = values.Count == 0 ? 0 : values.Max();
        var lowest = values.Count == 0 ? 0 : values.Min();
        _top = Math.Max(Ceiling, highest) + Headroom;
        _bottom = Math.Min(Floor, lowest - Headroom);
    }

    /// <summary>The band's top and bottom in items, so a test can see the stretch rather than guess it.</summary>
    public (double Top, double Bottom) Range => (_top, _bottom);

    /// <summary>
    /// Where a count sits from the top of a band of this height. A range of zero cannot happen - the floor and the ceiling keep
    /// the bottom below the top - but it is guarded rather than divided by.
    /// </summary>
    public double Y(double items, double height = Height)
    {
        var usable = height - Inset - TopInset;
        var span = _top - _bottom;
        if (span <= 0) return height - Inset;
        return height - Inset - (((items - _bottom) / span) * usable);
    }

    /// <summary>
    /// Where a slot sits across a band of this width. There is always a slot for today, whether or not it has a count yet, so a
    /// band of n counted days has n + 1 slots and today's mark is the last of them. Today used to be placed one step past the
    /// last slot when it had a count, which put it off the end of the band.
    /// </summary>
    /// <summary>
    /// Where a dot's centre sits across the band. The first dot is a radius in from the left edge and the last a radius in from
    /// the right, so no dot is ever cut in half by the canvas: a XAML Canvas does not clip its children, so a dot centred on
    /// zero drew as a half disc hanging off the band.
    /// </summary>
    public static double X(int index, int slots, double width, double radius = Dot)
    {
        if (slots <= 1) return radius;
        var usable = Math.Max(0, width - (2 * radius) - Inset);
        return radius + (index * (usable / (slots - 1)));
    }

    /// <summary>A dot's radius, which is what the band keeps clear at each end.</summary>
    public const double Dot = 4;

    /// <summary>How many slots a band has: one per counted workday, plus today.</summary>
    public static int Slots(TodayBandDto band)
    {
        ArgumentNullException.ThrowIfNull(band);
        return band.History.Count + 1;
    }

    /// <summary>Whether a tick is inside the band's range, so a tick is never drawn above the top or below the floor.</summary>
    public bool ShowsTick(int items) => items <= _top && items >= _bottom;
}
