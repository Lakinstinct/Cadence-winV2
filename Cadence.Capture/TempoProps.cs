using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Tempo;

namespace Cadence.Capture;

/// <summary>
/// Tempo's props, from the prototype's <c>TP</c> (the Mac's <c>Tempo/TempoProps.swift</c>). Hand props are drawn at the hand
/// point; the rest sit on the glass or in front of it at their own coordinates. Flat colours, no outlines.
/// </summary>
public static class TempoProps
{
    private static readonly Rgba White = Rgba.FromHex("#FFFFFF");

    private static class P
    {
        public static readonly Rgba Wood = CadenceTempoTokens.Prop.Wood;
        public static readonly Rgba Board = CadenceTempoTokens.Prop.Board;
        public static readonly Rgba Clip = CadenceTempoTokens.Prop.Clip;
        public static readonly Rgba Rule = CadenceTempoTokens.Prop.Rule;
        public static readonly Rgba Blue = CadenceTempoTokens.Prop.Blue;
        public static readonly Rgba BlueShade = CadenceTempoTokens.Prop.BlueShade;
        public static readonly Rgba Green = CadenceTempoTokens.Prop.Green;
        public static readonly Rgba Handle = CadenceTempoTokens.Prop.Handle;
        public static readonly Rgba Lens = CadenceTempoTokens.Prop.Lens;
        public static readonly Rgba SandGlass = CadenceTempoTokens.Prop.SandGlass;
        public static readonly Rgba Red = CadenceTempoTokens.Prop.Red;
        public static readonly Rgba Yellow = CadenceTempoTokens.Prop.Yellow;
        public static readonly Rgba Ice = CadenceTempoTokens.Prop.Ice;
        public static readonly Rgba Juice = CadenceTempoTokens.Prop.Juice;
        public static readonly Rgba Pink = CadenceTempoTokens.Prop.Pink;
        public static readonly Rgba Lamp = CadenceTempoTokens.Prop.Lamp;
        public static readonly Rgba Metal = CadenceTempoTokens.Prop.Metal;
        public static readonly Rgba Parchment = CadenceTempoTokens.Prop.Parchment;
        public static readonly Rgba Screen = CadenceTempoTokens.Prop.Screen;
        public static readonly Rgba Cardboard = CadenceTempoTokens.Prop.Cardboard;
        public static readonly Rgba CardboardShade = CadenceTempoTokens.Prop.CardboardShade;
        public static readonly Rgba CardboardLight = CadenceTempoTokens.Prop.CardboardLight;
        public static readonly Rgba Tape = CadenceTempoTokens.Prop.Tape;
        public static readonly Rgba Quilt = CadenceTempoTokens.Prop.Quilt;
    }

    /// <summary>Draws one prop at a point in drawing units.</summary>
    public static void Draw(TempoInk ink, TempoPose.Prop prop, (double X, double Y) at)
    {
        ArgumentNullException.ThrowIfNull(ink);
        var (x, y) = at;
        var k = CadenceTempoTokens.Ink;

        switch (prop)
        {
            // In a hand
            case TempoPose.Prop.Bell:
                ink.Rect(x - 1.6, y - 1, 3.2, 7, 1.4, P.Wood);
                ink.Fill($"M{x} {y + 4}c4.4 0 6.4 3.2 6.4 7v3.4l2 2.4h-16.8l2-2.4v-3.4c0-3.8 2-7 6.4-7z", CadenceTempoTokens.Sun);
                ink.Circle(x, y + 18.4, 2, k);
                break;
            case TempoPose.Prop.Clipboard:
                ink.Rect(x - 2, y - 20, 18, 23, 2.5, P.Board);
                ink.Rect(x, y - 17, 14, 18, 1, White);
                ink.Rect(x + 4, y - 21.5, 6, 4, 1.4, P.Clip);
                foreach (var d in new[] { 0.0, 5.0, 10.0 }) ink.Stroke($"M{x + 3} {y - 12 + d}h8", P.Rule, 1.8, round: true);
                break;
            case TempoPose.Prop.Mug:
                ink.Stroke($"M{x + 4} {y - 6}h3a3 3 0 010 6h-3", P.Blue, 2);
                ink.Rect(x - 5, y - 9, 10, 12, 2.4, P.Blue);
                ink.Stroke($"M{x - 2} {y - 13}q-2-2.5 0-5M{x + 2} {y - 13}q-2-2.5 0-5", k.WithAlpha(0.28), 1.4, round: true);
                break;
            case TempoPose.Prop.Mug2:
                ink.Stroke($"M{x - 4} {y - 6}h-3a3 3 0 000 6h3", P.Green, 2);
                ink.Rect(x - 5, y - 9, 10, 12, 2.4, P.Green);
                break;
            case TempoPose.Prop.Magnifier:
                ink.Stroke($"M{x} {y}L{x - 5} {y - 8}", P.Handle, 3.4, round: true);
                ink.Circle(x - 9, y - 14, 8, P.Lens.WithAlpha(0.45));
                ink.StrokeCircle(x - 9, y - 14, 8, P.Handle, 2.8);
                break;
            case TempoPose.Prop.Hourglass:
                ink.Rect(x - 9, y - 13, 18, 3, 1.4, P.Wood);
                ink.Rect(x - 9, y + 9, 18, 3, 1.4, P.Wood);
                ink.Fill($"M{x - 6} {y - 10}h12l-5 9.5l5 9.5h-12l5-9.5z", P.SandGlass);
                ink.Fill($"M{x - 3.2} {y - 6}h6.4l-3.2 4.4zM{x - 4.6} {y + 9}h9.2l-4.6-4.8z", CadenceTempoTokens.Sun);
                break;
            case TempoPose.Prop.Page:
            {
                var g = ink.Rotated(-12, at);
                g.Rect(x - 9, y - 20, 15, 17, 2, White);
                g.Rect(x - 9, y - 20, 15, 5, 2, P.Red);
                g.Text("28", x - 6.4, y - 6, 8, k);
                break;
            }
            case TempoPose.Prop.Note:
            {
                var g = ink.Rotated(8, at);
                g.Rect(x - 6, y - 18, 13, 13, 1.4, P.Yellow);
                g.Stroke($"M{x - 3} {y - 13}h7M{x - 3} {y - 9.5}h5", k.WithAlpha(0.5), 1.4, round: true);
                break;
            }
            case TempoPose.Prop.Drink:
                ink.Fill($"M{x - 5} {y - 13}h10l-1.6 13h-6.8z", P.Ice.WithAlpha(0.9));
                ink.Fill($"M{x - 4.4} {y - 8}h8.8l-1 8h-6.8z", P.Juice);
                ink.Stroke($"M{x + 1} {y - 13}l3-7", P.Pink, 1.6, round: true);
                ink.Circle(x - 4, y - 13, 2.6, P.Yellow);
                break;
            case TempoPose.Prop.Lantern:
                ink.Stroke($"M{x} {y}v5", P.Handle, 1.6);
                ink.Circle(x, y + 13, 10, P.Yellow.WithAlpha(0.28));
                ink.Rect(x - 5, y + 5, 10, 13, 3, P.Lamp);
                ink.Rect(x - 5.6, y + 4, 11.2, 2.6, 1.2, P.Handle);
                ink.Rect(x - 5.6, y + 17, 11.2, 2.6, 1.2, P.Handle);
                break;
            case TempoPose.Prop.Plug:
                ink.Stroke($"M{x + 4} {y}q16 4 10 20t-26 15", P.Clip, 2.4, round: true);
                ink.Rect(x + 2, y - 5, 10, 10, 2.4, P.Metal);
                ink.Stroke($"M{x + 12} {y - 2.6}h4M{x + 12} {y + 2.6}h4", P.Rule, 1.8, round: true);
                break;
            case TempoPose.Prop.Paper:
            {
                var g = ink.Rotated(-6, at);
                g.Rect(x - 7, y - 20, 16, 21, 1.6, White);
                foreach (var d in new[] { 0.0, 4.0, 8.0, 12.0 })
                {
                    g.Stroke($"M{x - 4} {y - 16 + d}h{(d == 12 ? 6 : 10)}", P.Rule, 1.6, round: true);
                }
                break;
            }
            case TempoPose.Prop.Pencil:
                ink.Stroke($"M{x} {y}l-7-8", CadenceTempoTokens.Sun, 3.2, round: true);
                ink.Stroke($"M{x - 7} {y - 8}l-2-2.4", k, 2, round: true);
                break;
            case TempoPose.Prop.Scroll:
                ink.Fill($"M{x} {y - 18}h16v44q0 4-4 4h-16", White);
                ink.Circle(x + 1, y - 18, 3, P.Parchment);
                for (var d = 0.0; d <= 30; d += 6) ink.Stroke($"M{x + 4} {y - 12 + d}h8", P.Green, 1.8, round: true);
                break;
            case TempoPose.Prop.Stamp:
                ink.Rect(x - 2, y - 2, 4, 9, 1.6, P.Wood);
                ink.Rect(x - 6, y + 6, 12, 5, 1.6, P.Red);
                break;
            case TempoPose.Prop.Cards:
                foreach (var (r, colour) in new[] { (-16.0, P.Blue), (0.0, P.Yellow), (16.0, P.Green) })
                {
                    ink.Rotated(r, at).Rect(x - 4, y - 19, 10, 15, 2, colour);
                }
                break;
            case TempoPose.Prop.Wrench:
                ink.Stroke($"M{x} {y}l9-9", P.Metal, 3.4, round: true);
                ink.Fill($"M{x + 7} {y - 13}a5 5 0 116 6l-2.4-2.4l-1.6 1.6z", P.Metal);
                break;
            case TempoPose.Prop.Chart:
                ink.Rect(x - 2, y - 20, 20, 18, 2.4, White);
                foreach (var (dx, dy) in new[] { (2.0, 8.0), (7.0, 5.0), (12.0, 7.0) })
                {
                    ink.Circle(x + dx, y - 20 + 18 - dy, 1.8, P.Blue);
                }
                break;
            case TempoPose.Prop.Baton:
                ink.Stroke($"M{x} {y}l14-10", White, 2.2, round: true);
                ink.Circle(x, y, 2.4, P.Handle);
                break;

            // On the glass
            case TempoPose.Prop.Headset:
                ink.Stroke("M13 56a37 37 0 0 1 74 0", k, 4);
                ink.Rect(9, 48, 9, 18, 4.5, k);
                ink.Rect(82, 48, 9, 18, 4.5, k);
                ink.Stroke("M84 64q-4 12-17 12", k, 2.4, round: true);
                ink.Circle(67, 76, 2.6, k);
                break;
            case TempoPose.Prop.Thermometer:
                ink.Stroke("M55 64l13 8", White, 3.4, round: true);
                ink.Stroke("M66 70.8l3 1.8", P.Red, 3.4, round: true);
                break;
            case TempoPose.Prop.Hat:
                ink.Fill("M38 26l12-26l12 26z", P.Pink);
                ink.Stroke("M42 18l16 0M45 11h10", P.Yellow, 2.4, round: true);
                ink.Circle(50, -1, 3.4, CadenceTempoTokens.Sun);
                break;
            case TempoPose.Prop.Glasses:
                ink.Circle(39, 54, 7, P.Lens.WithAlpha(0.35));
                ink.Circle(61, 54, 7, P.Lens.WithAlpha(0.35));
                ink.StrokeCircle(39, 54, 7, k, 2);
                ink.StrokeCircle(61, 54, 7, k, 2);
                ink.Stroke("M46 53h8", k, 2);
                break;

            // In front of the glass
            case TempoPose.Prop.Book:
                ink.Fill("M50 70l-22-5v20l22 5z", P.Blue);
                ink.Fill("M50 70l22-5v20l-22 5z", P.BlueShade);
                ink.Fill("M50 71l-19-4v16.4l19 4zM50 71l19-4v16.4l-19 4z", White);
                ink.Stroke("M35 72l11 2.4M35 76l11 2.4M54 74.4l11-2.4M54 78.4l11-2.4", P.Rule, 1.4, round: true);
                break;
            case TempoPose.Prop.Scarf:
                ink.Fill("M24 78q26 12 52 0v9q-26 12-52 0z", P.Blue);
                ink.Fill("M64 85l5 16l-8 1l-3-15z", P.BlueShade);
                break;
            case TempoPose.Prop.Lock:
                ink.Stroke("M43 76v-6a7 7 0 0114 0v6", P.Metal, 3.6);
                ink.Rect(38, 75, 24, 18, 4, CadenceTempoTokens.Sun);
                ink.Circle(50, 83, 2.4, k);
                ink.Stroke("M50 84v4", k, 2, round: true);
                break;
            case TempoPose.Prop.Laptop:
                ink.Fill("M34 74h32l-3 16h-26z", P.Metal);
                ink.Fill("M36.5 76h27l-2.4 12h-22.2z", P.Screen);
                ink.Stroke("M42 80h6M42 84h12", CadenceTempoTokens.Coral, 1.6, round: true);
                ink.Rect(28, 89, 44, 4, 2, P.Rule);
                break;
            case TempoPose.Prop.Box:
                ink.Rect(30, 72, 40, 24, 2.4, P.Cardboard);
                ink.Stroke("M30 78h40", P.CardboardShade, 2);
                ink.Rect(42, 81, 16, 8, 1.4, White);
                ink.Text("OCT", 44, 87.6, 6, k);
                break;
            case TempoPose.Prop.Parcel:
                ink.Rect(36, 74, 28, 20, 2.4, P.Cardboard);
                ink.Stroke("M50 74v20M36 82h28", P.Tape, 3);
                break;
            case TempoPose.Prop.Stack:
                ink.Rect(38, 62, 24, 15, 2.4, P.CardboardLight);
                ink.Stroke("M50 62v15", P.Tape, 2.6);
                ink.Rect(34, 76, 32, 18, 2.4, P.Cardboard);
                ink.Stroke("M50 76v18M34 84h32", P.Tape, 2.6);
                break;
            case TempoPose.Prop.Calendar:
            {
                var g = ink.Translated(70, 70);
                g.Rect(0, 0, 26, 28, 3, White);
                g.Rect(0, 0, 26, 7, 3, P.Red);
                for (var i = 0; i < 9; i++)
                {
                    g.Stroke($"M{4 + ((i % 3) * 7)} {12 + ((i / 3) * 5.4)}l1.6 1.6l3-3.2", P.Green, 1.6, round: true);
                }
                break;
            }
            case TempoPose.Prop.Metronome:
            {
                var g = ink.Translated(74, 66);
                g.Fill("M6 0h8l6 30h-20z", P.Board);
                g.Fill("M5 18h10l1.6 8h-13.2z", P.Wood);
                g.Stroke("M10 22l5-20", k, 1.8, round: true);
                break;
            }
            case TempoPose.Prop.Seal:
                ink.Circle(70, 100, 6, P.Red.WithAlpha(0.85));
                ink.Stroke("M67 100l2 2l4-4", White, 1.6, round: true);
                break;
            case TempoPose.Prop.Blanket:
                ink.Fill("M16 72q34-10 68 0l4 28q-38 8-76 0z", P.Quilt);
                ink.Stroke("M18 84q32-7 64 0M17 94q33-6 66 0", White.WithAlpha(0.7), 2.4);
                break;
            case TempoPose.Prop.Broom:
                ink.Stroke("M34 64l14 30", P.Board, 3, round: true);
                ink.Fill("M42 92l14-6l6 14l-16 3z", P.Yellow);
                break;
        }
    }
}
