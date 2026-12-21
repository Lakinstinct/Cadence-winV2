using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Motion;
using Cadence.DesignSystem.Tempo;

namespace Cadence.Capture;

/// <summary>
/// Draws Tempo the way the prototype's <c>tempo()</c> does (the Mac's <c>Tempo/TempoRenderer.swift</c>), in its 100 by 124
/// viewBox and in the same order: the shadow; then, inside the body move, the tilt and the pose's own transform - legs
/// behind, arms behind, the glass with its water, the head prop, legs in front, the front prop, arms in front - and the
/// badge last, outside every move.
///
/// This is the held pose: no clock is read, so nothing is caught mid-gesture, which is exactly what the Mac's reference
/// images are.
/// </summary>
public static class TempoRenderer
{
    /// <summary>The bubbles: x, radius and delay in seconds. A lively day shows the first one to three.</summary>
    public static readonly IReadOnlyList<(double X, double Radius, double Delay)> Bubbles = [(40, 2.2, 0), (58, 1.6, 0.42), (64, 2.6, 0.9)];

    private static readonly Rgba White = Rgba.FromHex("#FFFFFF");

    /// <summary>
    /// Draws one pose onto a canvas that is already the right size and background. An elapsed time in seconds puts the
    /// gesture at that moment; nil, or a spec that does not move, draws the held pose the references show.
    /// </summary>
    public static void Draw(PathCanvas canvas, TempoSpec spec, double? elapsed = null)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        ArgumentNullException.ThrowIfNull(spec);

        var ink = new TempoInk(canvas);
        var pose = spec.Pose;
        var lie = pose.Legs == TempoPose.LegsKind.Lie;

        // The shadow on the ground, outside every move.
        ink.Ellipse(lie ? 46 : 50, 104, lie ? 36 : 28, 3.5, CadenceTempoTokens.Shadow);

        // The gesture's body move, then the tilt, both around the feet. Held, both are at rest - which is the same
        // path, because a nil elapsed time makes every move return its resting value rather than skipping the move.
        var motion = new TempoMotion(spec.Beat, spec.Moves ? elapsed : null);
        var body = ink;
        if (pose.Go?.Body is { } move)
        {
            body = body.Around((CadenceTempoTokens.GroundPivotX, CadenceTempoTokens.GroundPivotY), inner => move switch
            {
                TempoPose.BodyMove.Breathe => inner.ScaledAbout(motion.Breathe().Width, motion.Breathe().Height),
                TempoPose.BodyMove.Rock => inner.RotatedAbout(motion.Rock()),
                TempoPose.BodyMove.Hop => inner.Translated(0, motion.Hop()),
                _ => inner,
            });
        }
        if (pose.Tilt != 0) body = body.Rotated(pose.Tilt, (CadenceTempoTokens.GroundPivotX, CadenceTempoTokens.GroundPivotY));

        // Sitting lowers the globe, lying turns it on its side, hopping lifts it.
        switch (pose.Legs)
        {
            case TempoPose.LegsKind.Lie:
                body = body.Around((CadenceTempoTokens.GlassCenterX, CadenceTempoTokens.GlassCenterY),
                    inner => inner.Translated(-2, 10).RotatedAbout(-80));
                break;
            case TempoPose.LegsKind.Sit:
            case TempoPose.LegsKind.Cross:
                body = body.Translated(0, 5);
                break;
            case TempoPose.LegsKind.Hop:
                body = body.Translated(0, -5);
                break;
        }

        Legs(body, pose, front: false);
        if (!pose.Left.Front) Arm(body, -1, pose.Left, pose.HeldLeft);
        if (!pose.Right.Front) Arm(body, 1, pose.Right, pose.HeldRight);
        Glass(body, spec);
        if (pose.Head is { } head) TempoProps.Draw(body, head, (0, 0));
        Legs(body, pose, front: true);
        if (pose.Front is { } front) TempoProps.Draw(body, front, (50, 84));
        if (pose.Left.Front) Arm(body, -1, pose.Left, pose.HeldLeft);
        if (pose.Right.Front) Arm(body, 1, pose.Right, pose.HeldRight);

        if (pose.Badge is { } badge) BadgeMark(ink, badge);
    }

    // ---- Glass, water, face ----------------------------------------------------------------------------------------

    private static void Glass(TempoInk ink, TempoSpec spec)
    {
        var pose = spec.Pose;
        var (cx, cy) = (CadenceTempoTokens.GlassCenterX, CadenceTempoTokens.GlassCenterY);
        var r = CadenceTempoTokens.GlassRadius;
        var ri = CadenceTempoTokens.WaterRadius;
        ink.Circle(cx, cy, r, CadenceTempoTokens.Glass);

        if (spec.Level > 0) Water(ink, spec, cy, ri);

        for (var d = -14.0; d <= 14; d += 14)
        {
            ink.Stroke($"M20 {cy + d}h{(d != 0 ? 4 : 6)}", CadenceTempoTokens.Metre, 2, round: true);
        }
        ink.StrokeCircle(cx, cy, r - 1.6, CadenceTempoTokens.Highlight, 3.2);
        ink.StrokeCircle(cx, cy, r, CadenceTempoTokens.GlassEdge, 1.2);
        ink.Stroke("M27.5 44A26 26 0 0 1 43 30.5", CadenceTempoTokens.Highlight, 5, round: true);
        ink.Circle(48.5, 29.5, 2.4, CadenceTempoTokens.Highlight);
        Face(ink, pose, cx, CadenceTempoTokens.EyeLine);
    }

    private static void Water(TempoInk ink, TempoSpec spec, double cy, double ri)
    {
        var y = Round1(cy + ri - (2 * ri * spec.Level));
        var surface = spec.Surface;
        var top = surface switch
        {
            TempoPose.WaterSurface.Choppy => $"M2 {y}q6-4.6 12 0" + string.Concat(Enumerable.Repeat("t12 0", 7)),
            TempoPose.WaterSurface.Calm => $"M2 {y}q12-1.4 24 0t24 0t24 0t24 0",
            TempoPose.WaterSurface.Still => $"M2 {y}H98",
            TempoPose.WaterSurface.Dotted => $"M2 {y}q12-2 24 0t24 0t24 0t24 0",
            _ => $"M2 {y}q12-3.2 24 0t24 0t24 0t24 0",
        };

        // The water is clipped to the inside of the glass, which is what keeps it off the rim.
        var clip = new List<(double, double)>();
        for (var i = 0; i < 96; i++)
        {
            var angle = i * Math.PI * 2 / 96;
            clip.Add((CadenceTempoTokens.GlassCenterX + (ri * Math.Cos(angle)), cy + (ri * Math.Sin(angle))));
        }
        // The Mac draws both on ink clipped to the inside of the glass, so the surface line stops at the rim instead of
        // running the whole width of the drawing. Only the fill was clipped here, and that unclipped line was the largest
        // single difference the comparison found. The dotted surface is dashed three on, four off, with round caps.
        var dotted = surface == TempoPose.WaterSurface.Dotted;
        ink.FillClipped(top + "V104H2z", clip, CadenceTempoTokens.Coral);
        ink.Stroke(top, CadenceTempoTokens.WaterSurface, 3, clip: clip,
            dashOn: dotted ? 3 : 0, dashOff: dotted ? 4 : 0);
    }

    private static void Face(TempoInk ink, TempoPose pose, double cx, double ey)
    {
        var k = CadenceTempoTokens.Ink;
        var my = ey + 10;
        var (l, r) = (cx - 11, cx + 11);

        void Line(string d) => ink.Stroke(d, k, 3, round: true);
        void Eye(double x, bool big = false, double dx = 0, double dy = 0)
        {
            ink.Ellipse(x + dx, ey + dy, big ? 4.2 : 3.2, big ? 4.6 : 4.4, k);
            ink.Circle(x + dx + 1, ey + dy - 1.6, 1.1, White);
        }

        if (pose.Eyes != TempoPose.EyesKind.Shades)
        {
            var blush = pose.Eyes == TempoPose.EyesKind.Droopy ? CadenceTempoTokens.Blush.WithAlpha(0.5) : CadenceTempoTokens.Blush.WithAlpha(0.26);
            ink.Ellipse(cx - 17, ey + 7, 4.5, 2.6, blush);
            ink.Ellipse(cx + 17, ey + 7, 4.5, 2.6, blush);
        }

        switch (pose.Eyes)
        {
            case TempoPose.EyesKind.Open: Eye(l); Eye(r); break;
            case TempoPose.EyesKind.Wide: Eye(l, big: true); Eye(r, big: true); break;
            case TempoPose.EyesKind.Aside: Eye(l, dx: -3); Eye(r, dx: -3); break;
            case TempoPose.EyesKind.Down: Eye(l, dy: 2.4); Eye(r, dy: 2.4); break;
            case TempoPose.EyesKind.Happy: Line($"M{l - 4} {ey + 1.5}q4-5.5 8 0M{r - 4} {ey + 1.5}q4-5.5 8 0"); break;
            case TempoPose.EyesKind.Calm: Line($"M{l - 3.5} {ey + 1}h7M{r - 3.5} {ey + 1}h7"); break;
            case TempoPose.EyesKind.Closed: Line($"M{l - 4} {ey - 1}q4 4.5 8 0M{r - 4} {ey - 1}q4 4.5 8 0"); break;
            case TempoPose.EyesKind.Droopy:
                Line($"M{l - 4} {ey}h8M{r - 4} {ey}h8");
                ink.Fill($"M{l - 3} {ey + 1.5}q3 3.4 6 0zM{r - 3} {ey + 1.5}q3 3.4 6 0z", k);
                break;
            case TempoPose.EyesKind.One:
                Line($"M{l - 4} {ey + 1.5}q4-5.5 8 0");
                Eye(r);
                break;
            case TempoPose.EyesKind.Worried:
                Eye(l);
                Eye(r);
                Line($"M{l - 4} {ey - 7.5}l7.5-2.2M{r + 4} {ey - 7.5}l-7.5-2.2");
                break;
            case TempoPose.EyesKind.Shades:
                string Lens(double x) => $"M{x - 7} {ey - 4.5}h14v3.5a5 5 0 01-5 5h-4a5 5 0 01-5-5z";
                ink.Fill(Lens(l) + Lens(r), k);
                ink.Stroke($"M{l + 7} {ey - 3.5}h{r - l - 14}", k, 2.4);
                ink.Stroke($"M{l - 3} {ey - 2.5}l3 3M{r - 3} {ey - 2.5}l3 3", White.WithAlpha(0.7), 1.2, round: true);
                break;
        }

        switch (pose.Mouth)
        {
            case TempoPose.MouthKind.Smile: Line($"M{cx - 5} {my - 1}q5 4.5 10 0"); break;
            case TempoPose.MouthKind.Grin:
                ink.Fill($"M{cx - 7} {my - 2.5}h14q0 9-7 9t-7-9z", k);
                ink.Fill($"M{cx - 4} {my + 4.6}q4-3.2 8 0q-1 1.9-4 1.9t-4-1.9z", CadenceTempoTokens.Tongue);
                break;
            case TempoPose.MouthKind.Yawn:
                ink.Ellipse(cx, my + 1, 4.2, 5.4, k);
                ink.Ellipse(cx, my + 3.6, 2.6, 1.8, CadenceTempoTokens.Tongue);
                break;
            case TempoPose.MouthKind.Rest: Line($"M{cx - 3.5} {my}h7"); break;
            case TempoPose.MouthKind.O: ink.Ellipse(cx, my, 2.4, 2.9, k); break;
            case TempoPose.MouthKind.Worry: Line($"M{cx - 5} {my + 2}q5-4 10 0"); break;
        }
    }

    // ---- Limbs -----------------------------------------------------------------------------------------------------

    /// <summary>An arm: a two-tone capsule from the shoulder, bent at the elbow, ending in a round hand that can hold a prop.</summary>
    private static void Arm(TempoInk ink, double side, TempoPose.Arm arm, TempoPose.Prop? prop)
    {
        (double X, double Y) Vector(double degrees)
        {
            var radians = degrees * Math.PI / 180;
            return (side * Math.Sin(radians), Math.Cos(radians));
        }

        var s = (X: CadenceTempoTokens.GlassCenterX + (side * CadenceTempoTokens.ShoulderOffset), Y: CadenceTempoTokens.ShoulderY);
        var u = Vector(arm.Shoulder);
        var w = Vector(arm.Shoulder + arm.Elbow);
        var e = (X: s.X + (CadenceTempoTokens.UpperArm * u.X), Y: s.Y + (CadenceTempoTokens.UpperArm * u.Y));
        var h = (X: e.X + (CadenceTempoTokens.Forearm * w.X), Y: e.Y + (CadenceTempoTokens.Forearm * w.Y));
        var path = $"M{Round1(s.X)} {Round1(s.Y)}L{Round1(e.X)} {Round1(e.Y)}L{Round1(h.X)} {Round1(h.Y)}";

        ink.Stroke(path, CadenceTempoTokens.Shade, 9.6, round: true, join: true);
        ink.Translated(-0.8, -1).Stroke(path, CadenceTempoTokens.Coral, 6.2, round: true, join: true);
        if (prop is { } held) TempoProps.Draw(ink, held, (Round1(h.X), Round1(h.Y)));
        ink.Circle(Round1(h.X), Round1(h.Y), 5.6, CadenceTempoTokens.Shade);
        ink.Circle(Round1(h.X) - 0.9, Round1(h.Y) - 1, 4.2, CadenceTempoTokens.Coral);
    }

    /// <summary>Feet and legs. Behind the glass for standing, in front of it for sitting.</summary>
    private static void Legs(TempoInk ink, TempoPose pose, bool front)
    {
        void Foot(double x, double y, double rotation = 0)
        {
            ink.Ellipse(x, y, 7.4, 4.4, CadenceTempoTokens.Shade, rotation);
            ink.Ellipse(x - 0.8, y - 1, 5.8, 3.2, CadenceTempoTokens.Coral, rotation, (x, y));
        }
        void Leg(double x1, double x2, double y2)
        {
            ink.Stroke($"M{x1} 88L{x2} {y2}", CadenceTempoTokens.Shade, 7.6, round: true);
            ink.Stroke($"M{x1 - 0.6} 88L{x2 - 0.6} {y2}", CadenceTempoTokens.Coral, 4.4, round: true);
        }

        switch (pose.Legs)
        {
            case TempoPose.LegsKind.Sit:
                if (!front) return;
                Foot(31, 100, -24);
                Foot(69, 100, 24);
                break;
            case TempoPose.LegsKind.Cross:
                if (!front) return;
                ink.Ellipse(50, 99, 25, 6.4, CadenceTempoTokens.Shade);
                ink.Ellipse(49, 98, 23, 4.8, CadenceTempoTokens.Coral);
                break;
            case TempoPose.LegsKind.Stride:
                if (front) return;
                Leg(43, 37, 98);
                Foot(35, 100, -8);
                Leg(57, 63, 96);
                Foot(65, 98, 10);
                break;
            case TempoPose.LegsKind.Tiptoe:
                if (front) return;
                Leg(44, 43, 101);
                Leg(56, 57, 101);
                Foot(42, 102, -18);
                Foot(58, 102, 18);
                break;
            case TempoPose.LegsKind.Hop:
                if (front) return;
                Leg(44, 42, 95);
                Leg(56, 58, 95);
                Foot(41, 96, -14);
                Foot(59, 96, 14);
                break;
            default:
                if (front) return;
                Leg(43, 41, 98);
                Leg(57, 59, 98);
                Foot(39, 100);
                Foot(61, 100);
                break;
        }
    }

    // ---- Badge -----------------------------------------------------------------------------------------------------

    /// <summary>Badges are kept for small signals only: a white disc at the top right carrying a symbol.</summary>
    private static void BadgeMark(TempoInk ink, TempoPose.BadgeKind kind)
    {
        var (bx, by) = (CadenceTempoTokens.BadgeCenterX, CadenceTempoTokens.BadgeCenterY);
        var k = CadenceTempoTokens.Ink;
        ink.Circle(bx, by + 1.5, 10.5, CadenceTempoTokens.BadgeShadow);
        ink.Circle(bx, by, 10, White);
        switch (kind)
        {
            case TempoPose.BadgeKind.Sun:
                ink.Circle(bx, by, 3, CadenceTempoTokens.Sun);
                for (var d = 0.0; d < 360; d += 45)
                {
                    var (sin, cos) = (Math.Sin(d * Math.PI / 180), Math.Cos(d * Math.PI / 180));
                    ink.Stroke(
                        $"M{Round1(bx + (4.8 * sin))} {Round1(by - (4.8 * cos))}L{Round1(bx + (6.6 * sin))} {Round1(by - (6.6 * cos))}",
                        CadenceTempoTokens.Sun, 1.6, round: true);
                }
                break;
            case TempoPose.BadgeKind.Question: ink.Text("?", bx - 3.9, by + 4.6, 13, k); break;
            case TempoPose.BadgeKind.Z:
                ink.Text("z", bx - 5.2, by + 5, 12, k);
                ink.Text("z", bx + 1.6, by - 1, 8, k);
                break;
            case TempoPose.BadgeKind.Confetti:
                ink.Fill($"M{bx - 5} {by + 6}L{bx - 1} {by - 4}L{bx + 3} {by + 2}z", CadenceTempoTokens.Prop.Pink);
                ink.Circle(bx + 4, by - 4, 1.4, CadenceTempoTokens.Sun);
                ink.Circle(bx + 5.5, by + 1, 1.2, CadenceTempoTokens.Prop.Blue);
                ink.Circle(bx + 1, by - 6.5, 1.1, CadenceTempoTokens.Prop.Green);
                break;
            case TempoPose.BadgeKind.Pause:
                ink.Rect(bx - 3.6, by - 4, 2.6, 8, 1.2, k);
                ink.Rect(bx + 1, by - 4, 2.6, 8, 1.2, k);
                break;
            case TempoPose.BadgeKind.Heart:
                ink.Fill(
                    $"M{bx} {by + 5}c-6-3.6-7.4-7-5.6-9.2c1.6-2 4.2-1.4 5.6.6c1.4-2 4-2.6 5.6-.6c1.8 2.2.4 5.6-5.6 9.2z",
                    CadenceTempoTokens.Blush);
                break;
            case TempoPose.BadgeKind.Bubble:
                foreach (var dx in new[] { -4.0, 0.0, 4.0 }) ink.Circle(bx + dx, by, 1.5, k);
                break;
            case TempoPose.BadgeKind.Bang: ink.Text("!", bx - 2.3, by + 5.2, 14, CadenceTempoTokens.Alarm); break;
        }
    }

    /// <summary>The prototype rounds coordinates to one decimal before writing them; so does Tempo here.</summary>
    private static double Round1(double value) => Math.Round(value * 10) / 10;
}
