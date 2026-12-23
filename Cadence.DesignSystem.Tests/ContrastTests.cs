using Cadence.DesignSystem.Colour;
using Xunit;

namespace Cadence.DesignSystem.Tests;

/// <summary>
/// UI-A11Y-03's numbers, measured rather than reviewed: text is at least 4.5 to 1 and a mark at least 3 to 1, in both themes,
/// on every ground the interface puts them on.
///
/// The requirement says "every world checked in its worst theme". This file covers the neutral and status tokens, which is the
/// part the interface draws words in; the colour worlds are a separate measurement and the row says so.
///
/// The family hues are deliberately not held to 3 to 1: each sits beside its own word (Delivery, Reviews, Initiative and the
/// rest), which is what UI-A11Y-02 requires, so the colour is never the only thing carrying the meaning. A legend dot that had
/// to reach 3 to 1 on white would have to be a different colour from the one the charts use.
/// </summary>
public class ContrastTests
{
    private static readonly ColorToken[] Text = [CadenceColor.Ink, CadenceColor.Ink2, CadenceColor.Ink3, CadenceColor.Good, CadenceColor.Warn];
    private static readonly ColorToken[] Grounds = [CadenceColor.Canvas, CadenceColor.Card, CadenceColor.Track];
    private static readonly ColorToken[] Marks = [CadenceColor.Brand, CadenceColor.Focus];

    public static TheoryData<string, string> TextPairs()
    {
        var data = new TheoryData<string, string>();
        foreach (var ink in Text)
        foreach (var ground in Grounds)
        {
            data.Add(ink.Name, ground.Name);
        }
        return data;
    }

    public static TheoryData<string, string> MarkPairs()
    {
        var data = new TheoryData<string, string>();
        foreach (var mark in Marks)
        foreach (var ground in Grounds)
        {
            data.Add(mark.Name, ground.Name);
        }
        return data;
    }

    private static ColorToken Named(string name) =>
        new[] { CadenceColor.Ink, CadenceColor.Ink2, CadenceColor.Ink3, CadenceColor.Good, CadenceColor.Warn,
                CadenceColor.Brand, CadenceColor.Focus, CadenceColor.Canvas, CadenceColor.Card, CadenceColor.Track }
            .Single(token => token.Name == name);

    [Theory]
    [MemberData(nameof(TextPairs))]
    public void TextReachesFourPointFiveToOneInBothThemes(string ink, string ground)
    {
        var inkToken = Named(ink);
        var groundToken = Named(ground);
        foreach (var dark in new[] { false, true })
        {
            var ratio = inkToken.Value(dark).ContrastWith(groundToken.Value(dark));
            Assert.True(ratio >= 4.5,
                $"{ink} on {ground} measures {ratio:0.00} to 1 in the {(dark ? "dark" : "light")} theme; text needs 4.5");
        }
    }

    [Theory]
    [MemberData(nameof(MarkPairs))]
    public void AMarkReachesThreeToOneInBothThemes(string mark, string ground)
    {
        var markToken = Named(mark);
        var groundToken = Named(ground);
        foreach (var dark in new[] { false, true })
        {
            var ratio = markToken.Value(dark).ContrastWith(groundToken.Value(dark));
            Assert.True(ratio >= 3.0,
                $"{mark} on {ground} measures {ratio:0.00} to 1 in the {(dark ? "dark" : "light")} theme; a mark needs 3");
        }
    }

    /// <summary>The one place text sits on a coloured fill rather than a ground: a primary button's label.</summary>
    [Fact]
    public void TheLabelOnABrandFillReachesFourPointFiveToOne()
    {
        foreach (var dark in new[] { false, true })
        {
            var ratio = CadenceColor.OnBrand.Value(dark).ContrastWith(CadenceColor.Brand.Value(dark));
            Assert.True(ratio >= 4.5, $"the label on brand measures {ratio:0.00} to 1 in the {(dark ? "dark" : "light")} theme");
        }
    }
}
