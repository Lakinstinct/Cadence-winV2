using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Tempo;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>
/// Pins the numbers Tempo carries, so a port that drifts shows up here rather than as a pose that is subtly wrong. Every
/// value is the one in the Mac's <c>Tempo/CadenceTempoTokens.swift</c> at b720f224.
/// </summary>
public class TempoTokensTests
{
    [Fact]
    public void ThePaletteIsThePrototypesOwn()
    {
        Assert.Equal(Rgba.FromHex("#FF7A45"), CadenceTempoTokens.Coral);
        Assert.Equal(Rgba.FromHex("#E2592B"), CadenceTempoTokens.Shade);
        Assert.Equal(Rgba.FromHex("#2A1710"), CadenceTempoTokens.Ink);
        Assert.Equal(Rgba.FromHex("#F5A524"), CadenceTempoTokens.Sun);
        Assert.Equal(Rgba.FromHex("#FFAF85"), CadenceTempoTokens.WaterSurface);
        Assert.Equal(Rgba.FromHex("#FF5F6D"), CadenceTempoTokens.Blush);
        Assert.Equal(Rgba.FromHex("#FF8C9A"), CadenceTempoTokens.Tongue);
        Assert.Equal(Rgba.FromHex("#D93B30"), CadenceTempoTokens.Alarm);
        // The glass is the one see-through colour: 86 per cent, over white.
        Assert.Equal(0xDB, CadenceTempoTokens.Glass.A);
        Assert.Equal(Rgba.FromHex("#FFC9AE"), CadenceTempoTokens.Tile.Bottom);
    }

    [Fact]
    public void TheViewBoxIsThePrototypesOwn()
    {
        Assert.Equal(0, CadenceTempoTokens.ViewBoxX);
        Assert.Equal(-12, CadenceTempoTokens.ViewBoxY);
        Assert.Equal(100, CadenceTempoTokens.ViewBoxWidth);
        Assert.Equal(124, CadenceTempoTokens.ViewBoxHeight);
        Assert.Equal(24, CadenceTempoTokens.Overflow);
        Assert.Equal(50, CadenceTempoTokens.GlassCenterX);
        Assert.Equal(58, CadenceTempoTokens.GlassCenterY);
        Assert.Equal(36, CadenceTempoTokens.GlassRadius);
        Assert.Equal(32.5, CadenceTempoTokens.WaterRadius);
        Assert.Equal(54, CadenceTempoTokens.EyeLine);
        Assert.Equal(83, CadenceTempoTokens.BadgeCenterX);
        Assert.Equal(100, CadenceTempoTokens.GroundPivotY);
    }

    [Fact]
    public void ADrawingIsAlwaysTheSameProportionTall()
    {
        Assert.Equal(124, CadenceTempoTokens.Size.HeightFor(100), 6);
        Assert.Equal(44 * 1.24, CadenceTempoTokens.Size.HeightFor(CadenceTempoTokens.Size.Panel), 6);
    }

    [Fact]
    public void ThePaceRulesAreTheOnesTheSpecNames()
    {
        Assert.Equal(480, CadenceTempoTokens.Pace.BriskBase);
        Assert.Equal(340, CadenceTempoTokens.Pace.BriskFloor);
        Assert.Equal(1100, CadenceTempoTokens.Pace.SlowBase);
        Assert.Equal(1600, CadenceTempoTokens.Pace.SlowCeiling);
        Assert.Equal(650, CadenceTempoTokens.Pace.RhythmBase);
        Assert.Equal(11, CadenceTempoTokens.PonderHour);
        Assert.Equal(18, CadenceTempoTokens.LanternHour);
        Assert.Equal(800, CadenceTempoTokens.Motion.DefaultPeriod);
        Assert.Equal(6, CadenceTempoTokens.Motion.BubbleRises);
        Assert.Equal(0.15, CadenceTempoTokens.Motion.BubbleLevel);
    }
}
