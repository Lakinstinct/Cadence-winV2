using Cadence.DesignSystem.Sound;

// Writes the six sounds where the app looks for them: `dotnet run --project tools/make-sounds -- <folder>`.
var folder = args.Length > 0 ? args[0] : Path.Combine("Cadence.App", "Assets", "Sounds");
Directory.CreateDirectory(folder);
foreach (var sound in SoundPolicy.All)
{
    var path = Path.Combine(folder, SoundPolicy.FileStem(sound) + ".wav");
    var bytes = SoundRender.Wav(sound);
    File.WriteAllBytes(path, bytes);
    var pcm = SoundRender.Pcm(sound);
    Console.WriteLine($"{Path.GetFileName(path)}: {pcm.Length} frames, {bytes.Length} bytes, {SoundRender.Loudness(pcm.Select(s => s / 32768.0).ToArray()):F2} LUFS");
}
