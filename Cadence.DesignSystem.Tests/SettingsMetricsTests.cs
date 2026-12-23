using Cadence.DesignSystem.Geometry;
using Cadence.DesignSystem.Settings;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>
/// The Mac's two Settings widths, read from <c>Settings/SettingsStyle.swift</c> at b720f22: <c>navWidth</c> is
/// <c>CadenceSpace.s40 * 4</c> and <c>bodyMaxWidth</c> is <c>CadenceSpace.s48 * 15</c>. The numbers are pinned so a token
/// change that moves them has to say so here, and the formulas are checked so the numbers cannot drift from the tokens.
/// </summary>
public sealed class SettingsMetricsTests
{
    [Fact]
    public void TheSideListIsThePrototypesFourFortyPointSteps()
    {
        Assert.Equal(160, SettingsMetrics.NavWidth);
        Assert.Equal(CadenceSpace.S40 * 4, SettingsMetrics.NavWidth);
    }

    [Fact]
    public void TheBodyStopsAtFifteenFortyEightPointSteps()
    {
        Assert.Equal(720, SettingsMetrics.BodyMaxWidth);
        Assert.Equal(CadenceSpace.S48 * 15, SettingsMetrics.BodyMaxWidth);
    }

    /// <summary>
    /// The Mac's row height (CadenceSpace.swift:49, <c>settingsRow</c> 44), which the Windows token carries and nothing
    /// asserted: UI-SET-02 asks for 44-high rows and had only the width half proved.
    /// </summary>
    [Fact]
    public void ASettingsRowIsFortyFourPointsHighAsTheMacsIs()
    {
        Assert.Equal(44, CadenceSize.SettingsRow);
        Assert.Equal(CadenceSpace.S40 + CadenceSpace.S4, CadenceSize.SettingsRow);
    }

    [Fact]
    public void TheBodyCapIsWiderThanTheListSoTheTwoColumnsCannotCollide()
    {
        Assert.True(SettingsMetrics.BodyMaxWidth > SettingsMetrics.NavWidth);
    }
}
