using System.Globalization;
using System.Text;
using Cadence.Contracts;
using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Icons;
using Cadence.DesignSystem.Mark;

// Writes SVG for the mark states and the glyphs, so a drawing can be looked at before there is a Windows build.
// Usage: Cadence.Preview <output folder>
var outDir = args.Length > 0 ? args[0] : "preview";
Directory.CreateDirectory(outDir);

static string Hex(Rgba c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";
static string F(double v) => v.ToString("0.###", CultureInfo.InvariantCulture);

// Degrees clockwise from twelve o'clock, on a circle drawn with y down.
static (double X, double Y) Point(double cx, double cy, double r, double degrees)
{
    var a = degrees * Math.PI / 180;
    return (cx + r * Math.Sin(a), cy - r * Math.Cos(a));
}

static string ArcPath(double cx, double cy, double r, double from, double to)
{
    if (to - from >= 360) return $"M{F(cx)} {F(cy - r)}A{F(r)} {F(r)} 0 1 1 {F(cx - 0.001)} {F(cy - r)}";
    var (x1, y1) = Point(cx, cy, r, from);
    var (x2, y2) = Point(cx, cy, r, to);
    var large = to - from > 180 ? 1 : 0;
    return $"M{F(x1)} {F(y1)}A{F(r)} {F(r)} 0 {large} 1 {F(x2)} {F(y2)}";
}

string MarkSvg(MarkForm form, MarkDrawing.BarStyle bar, int scale)
{
    var d = MarkDrawing.Of(form, bar);
    var ground = Hex(BarHue.Reference(bar.Bar));
    var size = CadenceMarkTokens.Side * scale;
    var sb = new StringBuilder();
    sb.Append($"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{size}\" height=\"{size}\" viewBox=\"0 0 {F(CadenceMarkTokens.Side)} {F(CadenceMarkTokens.Side)}\">");
    sb.Append($"<rect width=\"{F(CadenceMarkTokens.Side)}\" height=\"{F(CadenceMarkTokens.Side)}\" fill=\"{ground}\"/>");

    if (d.WaterPart is { } water)
    {
        var clipId = "clip" + Guid.NewGuid().ToString("N")[..8];
        var bottom = water.CentreY + water.Radius + 1;
        sb.Append($"<defs><clipPath id=\"{clipId}\"><rect x=\"{F(water.CentreX - water.Radius)}\" y=\"{F(water.TopY)}\" width=\"{F(2 * water.Radius)}\" height=\"{F(bottom - water.TopY)}\"/></clipPath></defs>");
        var lit = water.Colour;
        if (d.Lift > 1)
        {
            byte Lift(byte c) => (byte)Math.Min(255, Math.Round(c * d.Lift));
            lit = new Rgba(Lift(water.Colour.R), Lift(water.Colour.G), Lift(water.Colour.B));
        }
        sb.Append($"<circle cx=\"{F(water.CentreX)}\" cy=\"{F(water.CentreY)}\" r=\"{F(water.Radius)}\" fill=\"{Hex(lit)}\" fill-opacity=\"{F(water.Opacity)}\" clip-path=\"url(#{clipId})\"/>");
    }
    if (d.RingPart is { } ring)
    {
        var dash = ring.Dash is null ? "" : $" stroke-dasharray=\"{string.Join(' ', ring.Dash.Select(F))}\"";
        sb.Append($"<path d=\"{ArcPath(ring.CentreX, ring.CentreY, ring.Radius, ring.FromDegrees, ring.ToDegrees)}\" fill=\"none\" stroke=\"{Hex(ring.Colour)}\" stroke-opacity=\"{F(ring.Opacity)}\" stroke-width=\"{F(ring.Width)}\" stroke-linecap=\"round\"{dash}/>");
    }
    foreach (var accent in d.Accents)
    {
        var dash = accent.Dash is null ? "" : $" stroke-dasharray=\"{string.Join(' ', accent.Dash.Select(F))}\"";
        var cap = accent.Dash is null ? "round" : "butt";
        sb.Append($"<path d=\"{ArcPath(accent.CentreX, accent.CentreY, accent.Radius, accent.FromDegrees, accent.ToDegrees)}\" fill=\"none\" stroke=\"{Hex(accent.Colour)}\" stroke-opacity=\"{F(accent.Opacity)}\" stroke-width=\"{F(accent.Width)}\" stroke-linecap=\"{cap}\"{dash}/>");
    }
    foreach (var disc in d.Discs)
    {
        sb.Append($"<circle cx=\"{F(disc.CentreX)}\" cy=\"{F(disc.CentreY)}\" r=\"{F(disc.Radius)}\" fill=\"{Hex(disc.Colour)}\" fill-opacity=\"{F(d.BreathOpacity)}\"/>");
        if (disc.Cut == MarkForm.SolidCut.Hollow)
        {
            sb.Append($"<circle cx=\"{F(disc.CentreX)}\" cy=\"{F(disc.CentreY)}\" r=\"{F(CadenceMarkTokens.HollowCutRadius)}\" fill=\"none\" stroke=\"{ground}\" stroke-width=\"{F(CadenceMarkTokens.HollowCutStroke)}\"/>");
        }
        else if (disc.Cut == MarkForm.SolidCut.Bang)
        {
            var bar0 = CadenceMarkTokens.BangBar;
            sb.Append($"<rect x=\"{F(bar0.X)}\" y=\"{F(bar0.Y)}\" width=\"{F(bar0.Width)}\" height=\"{F(bar0.Height)}\" rx=\"{F(CadenceMarkTokens.BangBarCorner)}\" fill=\"{ground}\"/>");
            sb.Append($"<circle cx=\"{F(CadenceMarkTokens.BangDot.X)}\" cy=\"{F(CadenceMarkTokens.BangDot.Y)}\" r=\"{F(CadenceMarkTokens.BangDotRadius)}\" fill=\"{ground}\"/>");
        }
    }
    if (d.CentrePart is { } centre)
    {
        if (Math.Abs(centre.Width - centre.Radius) < 0.001)
        {
            sb.Append($"<circle cx=\"{F(centre.CentreX)}\" cy=\"{F(centre.CentreY)}\" r=\"{F(centre.Radius)}\" fill=\"{Hex(centre.Colour)}\" fill-opacity=\"{F(centre.Opacity)}\"/>");
        }
        else
        {
            sb.Append($"<circle cx=\"{F(centre.CentreX)}\" cy=\"{F(centre.CentreY)}\" r=\"{F(centre.Radius)}\" fill=\"none\" stroke=\"{Hex(centre.Colour)}\" stroke-opacity=\"{F(centre.Opacity)}\" stroke-width=\"{F(centre.Width)}\"/>");
        }
    }
    sb.Append("</svg>");
    return sb.ToString();
}

string GlyphSvg(IconGlyph glyph, double px, string ink)
{
    var sb = new StringBuilder();
    sb.Append($"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{F(px)}\" height=\"{F(px)}\" viewBox=\"0 0 {F(glyph.ViewBox)} {F(glyph.ViewBox)}\" fill=\"none\" stroke=\"{ink}\" stroke-width=\"{F(IconGlyph.StrokeWidth)}\" stroke-linecap=\"round\" stroke-linejoin=\"round\">");
    foreach (var d in glyph.Primary) sb.Append($"<path d=\"{d}\"/>");
    foreach (var d in glyph.Secondary) sb.Append($"<path d=\"{d}\" stroke-opacity=\"{F(IconGlyph.SecondaryOpacity)}\"/>");
    foreach (var d in glyph.Filled) sb.Append($"<path d=\"{d}\" fill=\"{ink}\" stroke=\"none\"/>");
    sb.Append("</svg>");
    return sb.ToString();
}

var index = new StringBuilder("# Preview index\n\n");
var markDir = Path.Combine(outDir, "marks");
Directory.CreateDirectory(markDir);
foreach (var specimen in new[] { ("light", MarkDrawing.LightBar), ("dark", MarkDrawing.DarkBar) })
{
    foreach (var state in Enum.GetValues<DayState>())
    {
        var form = MarkForm.ForState(state, 0.6, allResolved: false, discreet: false);
        var file = Path.Combine(markDir, $"{state.ToString().ToLowerInvariant()}-{specimen.Item1}.svg");
        File.WriteAllText(file, MarkSvg(form, specimen.Item2, 4));
        index.AppendLine($"- marks/{Path.GetFileName(file)}");
    }
    var discreet = Path.Combine(markDir, $"discreet-{specimen.Item1}.svg");
    File.WriteAllText(discreet, MarkSvg(MarkForm.Discreet, specimen.Item2, 4));
    index.AppendLine($"- marks/{Path.GetFileName(discreet)}");
}

var glyphDir = Path.Combine(outDir, "glyphs");
Directory.CreateDirectory(glyphDir);
foreach (var glyph in IconSet.All)
{
    File.WriteAllText(Path.Combine(glyphDir, $"{glyph.Name}.svg"), GlyphSvg(glyph, 24, "#121116"));
    index.AppendLine($"- glyphs/{glyph.Name}.svg");
}
File.WriteAllText(Path.Combine(outDir, "INDEX.md"), index.ToString());
Console.WriteLine($"wrote {Directory.GetFiles(markDir).Length} marks and {Directory.GetFiles(glyphDir).Length} glyphs to {outDir}");
