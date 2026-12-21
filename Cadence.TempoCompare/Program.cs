using Cadence.Capture;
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

        if (string.IsNullOrEmpty(references) || !Directory.Exists(references))
        {
            Console.Error.WriteLine($"tempo-compare: no reference folder at '{references}'. Nothing was compared.");
            File.WriteAllLines(report, ["No reference folder was found, so no pose was compared."]);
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
    private static string Wire(TempoPose.PoseName name) => name.ToString().ToLowerInvariant();
}
