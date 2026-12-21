using Cadence.Capture;
using Cadence.DesignSystem.Colour;
using Cadence.DesignSystem.Motion;
using Cadence.DesignSystem.Tempo;

namespace Cadence.TempoCompare;

/// <summary>
/// Measures every Tempo pose against the Mac's own reference images and prints what it found. Report only: it never fails,
/// because a pose that differs is a measurement, not a broken build.
///
/// The references are the Mac's, read from a checkout named on the command line - they are not in this repository and are
/// not copied into it. Each pose is drawn at the reference's own geometry and ground, and the difference is counted
/// against the Mac's own snapshot tolerance.
/// </summary>
internal static class Program
{
    private static int Main(string[] args)
    {
        var references = args.Length > 0 ? args[0] : "";
        var report = args.Length > 1 ? args[1] : "tempo-comparison.txt";
        // An optional folder to write what this side drew into, so a person can look at a pose instead of reading a
        // percentage. Nothing in the measurement depends on it; it is the same render, saved.
        var dump = args.Length > 2 && args[2].Length > 0 ? args[2] : null;
        if (dump is not null) Directory.CreateDirectory(dump);
        // An optional pose name writes one filmstrip instead of the comparison: the same pose across one gesture, so a
        // person can see that the motion is coherent. It proves the gesture is not broken, inverted or a jump; it cannot
        // prove the timing matches the Mac's, because no Mac rendered a gesture to compare against.
        var filmstrip = args.Length > 3 && args[3].Length > 0 ? args[3] : null;

        if (string.IsNullOrEmpty(references) || !Directory.Exists(references))
        {
            Console.Error.WriteLine($"tempo-compare: no reference folder at '{references}'. Nothing was compared.");
            File.WriteAllLines(report, ["No reference folder was found, so no pose was compared."]);
            return 0;
        }

        if (filmstrip is not null)
        {
            Filmstrip(filmstrip, TempoComparison.Backgrounds[0].Background, Path.Combine(dump ?? ".", $"filmstrip-{filmstrip}.png"));
            return 0;
        }

        var results = new List<TempoComparison.Result>();
        foreach (var pose in TempoPose.All)
        {
            foreach (var (theme, background) in TempoComparison.Backgrounds)
            {
                foreach (var scale in new[] { 1, 2 })
                {
                    var name = $"{Wire(pose.Name)}-{theme}@{scale}x.png";
                    var path = Path.Combine(references, name);
                    if (dump is not null)
                    {
                        var canvas = TempoComparison.Render(TempoSpec.ForPose(pose.Name), background, scale);
                        using var file = File.Create(Path.Combine(dump, name));
                        PngWriter.WriteBgra(file, canvas.Width, canvas.Height, canvas.ToBgra());
                    }
                    if (!File.Exists(path))
                    {
                        results.Add(new TempoComparison.Result(
                            pose.Name.ToString(), theme, scale, false, $"no reference named {name}", 0, 0, 0, 0));
                        continue;
                    }
                    results.Add(TempoComparison.Compare(pose.Name, theme, scale, background, File.ReadAllBytes(path)));
                }
            }
        }

        var compared = results.Where(r => r.Comparable).ToList();
        var padding = results.Count(r => r.PaddingRowSkipped);
        var matched = compared.Where(r => r.Matches).ToList();
        var notCompared = results.Where(r => !r.Comparable).ToList();

        var lines = new List<string>
        {
            "Tempo, measured against the Mac's own references",
            "",
            $"references: {references}",
            $"poses: {TempoPose.All.Count}, of which {TempoComparison.TextPoses.Count} carry letters and are not comparable",
            $"comparisons made: {compared.Count}, matched: {matched.Count}, differed: {compared.Count - matched.Count}",
            "",
            "Each pose, each theme, each scale:",
        };
        lines.AddRange(results.Select(r => r.Line()));

        lines.Add("");
        lines.Add("--- diagnosis ---");
        if (padding > 0)
        {
            lines.Add($"diag {padding} of the comparisons skipped the reference's last row: it is black in every one of the "
                    + "Mac's 196 images, because its bitmap is a fraction of a point taller than the drawing and the row "
                    + "that rounds it up was never painted. That row is padding, not a drawing, and skipping it is worth "
                    + "0.60% of the frame at 1x and 0.30% at 2x.");
        }
        var detailed = compared.Where(r => r.Detail is not null).Select(r => (Result: r, Detail: r.Detail!)).ToList();
        var allDiffering = detailed.Sum(d => d.Detail.Differing);
        var allEdge = detailed.Sum(d => d.Detail.OnEdge);
        var edgeShare = allDiffering == 0 ? 0 : 100.0 * allEdge / allDiffering;
        lines.Add($"diag differing pixels across every comparison: {allDiffering}, of which {allEdge} ({edgeShare:F1}%) "
                + "sit on an edge in the reference. A share near all of them is antialiasing; a share well below it is "
                + "colour in the flat parts, which antialiasing cannot explain.");

        var moved = detailed.Where(d => d.Detail.ShiftX != 0 || d.Detail.ShiftY != 0).ToList();
        lines.Add($"diag comparisons a whole-pixel move would fit better: {moved.Count} of {detailed.Count}");
        foreach (var group in moved.GroupBy(d => (d.Detail.ShiftX, d.Detail.ShiftY)).OrderByDescending(g => g.Count()).Take(4))
        {
            lines.Add($"diag   by ({group.Key.ShiftX},{group.Key.ShiftY}): {group.Count()} comparisons");
        }

        var ourMean = allDiffering == 0 ? 0 : detailed.Sum(d => d.Detail.ChannelSum) / (double)allDiffering;
        lines.Add($"diag this side: mean channel {ourMean:F1} over every pixel that differs");

        // The Mac against itself, which is the floor any independent renderer is measured against.
        var floors = new List<double>();
        var floorChannels = new List<double>();
        foreach (var pose in TempoPose.All)
        {
            foreach (var (theme, _) in TempoComparison.Backgrounds)
            {
                var one = Path.Combine(references, $"{Wire(pose.Name)}-{theme}@1x.png");
                var two = Path.Combine(references, $"{Wire(pose.Name)}-{theme}@2x.png");
                if (!File.Exists(one) || !File.Exists(two)) continue;
                var (floorShare, floorChannel) = TempoComparison.SelfFloor(File.ReadAllBytes(one), File.ReadAllBytes(two));
                floors.Add(floorShare);
                floorChannels.Add(floorChannel);
            }
        }
        if (floors.Count > 0)
        {
            floors.Sort();
            lines.Add($"diag the Mac against itself, its own 2x image averaged down to 1x, same tolerance: median "
                    + $"{floors[floors.Count / 2]:P2} of pixels differ, mean channel {floorChannels.Average():F1}. That is "
                    + "the difference the same drawing shows when only the sampling has changed, so it is the floor an "
                    + "independent renderer is measured against.");
        }

        // Both numbers on every run, the frame-origin share and the best-shift share, and the floor beside them. The
        // aligned figure is the real one, but printing it alone would let a later reader think the check got easier, so
        // the two are always shown together: when they agree, the frame is aligned and there is nothing to compensate
        // for. The gap to the Mac's own floor is the number that matters; the percentage on its own says little.
        var originShares = detailed.Select(d => d.Result.DifferingShare).OrderBy(v => v).ToList();
        var shiftedShares = detailed.Select(d => d.Detail.ShareAtShift).OrderBy(v => v).ToList();
        var originMedian = originShares[originShares.Count / 2];
        var shiftedMedian = shiftedShares[shiftedShares.Count / 2];
        var floorMedian = floors.Count == 0 ? 0 : floors[floors.Count / 2];
        lines.Add($"diag differing share at the frame origin: median {originMedian:P2}, mean {originShares.Average():P2}. "
                + $"At the best whole-pixel shift: median {shiftedMedian:P2}, mean {shiftedShares.Average():P2}, with "
                + $"{moved.Count} of {detailed.Count} comparisons moved. Both are printed on every run so the aligned figure "
                + "can never be read as an easier check: they agree when the frame is aligned.");
        if (floors.Count > 0)
        {
            lines.Add($"diag against the Mac's own floor of {floorMedian:P2}, this side is {(shiftedMedian - floorMedian) * 100:F2} "
                    + "points above it at the aligned reading. That gap, not the percentage, is what is left to close.");
        }

        lines.Add("diag the seven that differ most, and where the difference sits:");
        foreach (var (result, detail) in detailed.OrderByDescending(d => d.Result.DifferingShare).Take(7))
        {
            var onEdges = detail.Differing == 0 ? 0 : 100.0 * detail.OnEdge / detail.Differing;
            lines.Add($"diag   {result.Pose} {result.Theme}@{result.Scale}x: {result.DifferingShare:P2} differ, "
                    + $"box {detail.Left},{detail.Top} to {detail.Right},{detail.Bottom} of {result.Width}x{result.Height}, "
                    + $"edge {onEdges:F0}%, mean channel {detail.MeanChannel:F1}, "
                    + $"best shift ({detail.ShiftX},{detail.ShiftY}) at {detail.ShareAtShift:P2}");
        }

        foreach (var (result, detail) in detailed.OrderByDescending(d => d.Result.DifferingShare).Take(2))
        {
            lines.Add($"diag the heaviest pixels in {result.Pose} {result.Theme}@{result.Scale}x:");
            foreach (var pixel in detail.Worst)
            {
                lines.Add($"diag   at {pixel.X},{pixel.Y}: reference ({pixel.ReferenceR},{pixel.ReferenceG},{pixel.ReferenceB}), "
                        + $"drawn ({pixel.DrawnR},{pixel.DrawnG},{pixel.DrawnB}), channel {pixel.Channel}");
            }
        }

        lines.Add("");
        lines.Add("Not compared, and why:");
        foreach (var pose in TempoComparison.TextPoses)
        {
            lines.Add($"  {pose.Pose}: carries {pose.Carries}. A glyph needs the same font the Mac rendered with, so this "
                    + "side cannot draw it and a comparison would be a false match rather than a measurement.");
        }

        foreach (var line in lines) Console.WriteLine(line);
        File.WriteAllLines(report, lines);
        return 0;
    }

    /// <summary>The Mac's file name for a pose: lower case, with the run-together names kept as they are.</summary>
    /// <summary>One pose across one gesture: the start of a cycle, a quarter, a half, three quarters, and the end.</summary>
    private static void Filmstrip(string poseName, Rgba background, string output)
    {
        var pose = Enum.Parse<TempoPose.PoseName>(poseName, ignoreCase: true);
        var spec = TempoSpec.ForPose(pose);
        var cycle = spec.Beat * 2;
        double?[] times = [0, cycle * 0.25, cycle * 0.5, cycle * 0.75, cycle * CadenceMotion.TempoBeats];
        const int scale = 2;
        var frames = times.Select(t => TempoComparison.Render(spec, background, scale, t)).ToList();
        var (w, h) = (frames[0].Width, frames[0].Height);
        var strip = new byte[w * frames.Count * h * 4];
        for (var f = 0; f < frames.Count; f++)
        {
            var pixels = frames[f].ToBgra();
            for (var y = 0; y < h; y++)
            {
                Array.Copy(pixels, y * w * 4, strip, ((y * w * frames.Count) + (f * w)) * 4, w * 4);
            }
        }
        using var file = File.Create(output);
        PngWriter.WriteBgra(file, w * frames.Count, h, strip);
        Console.WriteLine($"filmstrip: {pose} at {string.Join(", ", times.Select(t => t!.Value.ToString("F3")))} s -> {output}");
    }

    private static string Wire(TempoPose.PoseName name) => name.ToString().ToLowerInvariant();
}
