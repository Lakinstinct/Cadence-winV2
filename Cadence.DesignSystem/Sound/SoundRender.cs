namespace Cadence.DesignSystem.Sound;

/// <summary>
/// The six sounds themselves, computed rather than recorded: the same notes, the same envelope and the same normalisation
/// the core's <c>make_sounds</c> uses for the Mac's files, written here as 16-bit PCM instead of CAF because Windows does
/// not play CAF.
///
/// Nothing is sampled from anywhere, so two runs give the same bytes and the sounds are clearly ours. The Mac's table is
/// the source of truth: if a note changes there, it changes here.
/// </summary>
public static class SoundRender
{
    public const int SampleRate = 44_100;

    /// <summary>Every sound is cut at 699 ms, where its gain is still far below the 16-bit noise floor.</summary>
    public const int MaxFrames = 699 * SampleRate / 1000;

    private const double NotePeak = 0.1;
    private const double NoteFloor = 0.0001;
    private const double Attack = 0.012;
    private const double TargetLufs = -18.0;

    /// <summary>One note of a sound: its frequency, when it starts and how long it rings, in milliseconds.</summary>
    public readonly record struct Note(double Hz, int StartMs, int LengthMs);

    /// <summary>The notes of each sound, exactly as the spec's table and the core's generator have them.</summary>
    public static IReadOnlyList<Note> Notes(CadenceSound sound) => sound switch
    {
        CadenceSound.DayStart => [new Note(587.33, 0, 320)],
        CadenceSound.CaptureSaved => [new Note(880, 0, 160), new Note(1174.66, 60, 220)],
        CadenceSound.PlanCommitted => [new Note(587.33, 0, 300), new Note(739.99, 70, 300), new Note(880, 140, 360)],
        CadenceSound.RingClosed =>
        [
            new Note(587.33, 0, 700),
            new Note(739.99, 0, 700),
            new Note(880, 0, 700),
            new Note(1174.66, 90, 600),
        ],
        CadenceSound.StreakMilestone =>
        [
            new Note(587.33, 0, 300),
            new Note(659.25, 55, 300),
            new Note(739.99, 110, 300),
            new Note(880, 165, 300),
            new Note(1174.66, 220, 400),
        ],
        CadenceSound.AgentLogged => [new Note(1318.51, 0, 120)],
        _ => throw new ArgumentOutOfRangeException(nameof(sound)),
    };

    /// <summary>The sound as 16-bit samples, normalised near -18 LUFS unless that would put its peak above -1 dBFS.</summary>
    public static short[] Pcm(CadenceSound sound)
    {
        var raw = Mix(sound);
        var peak = raw.Max(Math.Abs);
        var wanted = Math.Pow(10.0, (TargetLufs - Loudness(raw)) / 20.0);
        var ceiling = Math.Pow(10.0, -1.0 / 20.0);
        var allowed = ceiling / peak;
        var scale = Math.Min(wanted, allowed);

        var pcm = new short[raw.Length];
        for (var index = 0; index < raw.Length; index++)
        {
            var value = Math.Round(raw[index] * scale * 32767);
            pcm[index] = (short)Math.Clamp(value, -32767, 32767);
        }
        return pcm;
    }

    /// <summary>The unscaled mix, one value per frame.</summary>
    public static double[] Mix(CadenceSound sound)
    {
        var notes = Notes(sound);
        var end = notes.Max(note => note.StartMs + note.LengthMs);
        var frames = Math.Min(end * SampleRate / 1000, MaxFrames);
        var output = new double[frames];

        foreach (var note in notes)
        {
            var start = note.StartMs / 1000.0;
            var length = note.LengthMs / 1000.0;
            for (var frame = 0; frame < frames; frame++)
            {
                var t = (double)frame / SampleRate - start;
                if (t < 0 || t >= length) continue;
                output[frame] += Math.Sin(2 * Math.PI * note.Hz * t) * Gain(t, length);
            }
        }
        return output;
    }

    /// <summary>The prototype's gain at <paramref name="t"/> seconds into a note of <paramref name="length"/> seconds.</summary>
    public static double Gain(double t, double length)
    {
        if (t < Attack) return NotePeak * t / Attack;
        return NotePeak * Math.Pow(NoteFloor / NotePeak, (t - Attack) / (length - Attack));
    }

    /// <summary>
    /// An approximation of integrated loudness (ITU-R BS.1770, mono) that fits a file shorter than one gating block: K
    /// weighting, then the mean square over one 400 ms block padded with silence, then -0.691 + 10 log10. Block overlap and
    /// gating are left out; every sound has all its energy in the first 400 ms, so the single block holds the whole sound.
    /// </summary>
    public static double Loudness(double[] samples)
    {
        var block = SampleRate * 4 / 10;
        var x = new double[block];
        Array.Copy(samples, x, Math.Min(samples.Length, block));
        foreach (var stage in KWeighting()) x = stage.Run(x);

        var sum = 0.0;
        foreach (var value in x) sum += value * value;
        return -0.691 + 10 * Math.Log10(sum / block);
    }

    /// <summary>The file the app plays: a RIFF/WAVE header and the samples, little endian, mono, 16-bit.</summary>
    public static byte[] Wav(CadenceSound sound)
    {
        var pcm = Pcm(sound);
        var data = pcm.Length * 2;
        var bytes = new byte[44 + data];
        var writer = new Span<byte>(bytes);

        Ascii(writer[..4], "RIFF");
        BitConverter.TryWriteBytes(writer[4..8], 36 + data);
        Ascii(writer[8..12], "WAVE");
        Ascii(writer[12..16], "fmt ");
        BitConverter.TryWriteBytes(writer[16..20], 16);          // PCM chunk size
        BitConverter.TryWriteBytes(writer[20..22], (short)1);    // PCM
        BitConverter.TryWriteBytes(writer[22..24], (short)1);    // mono
        BitConverter.TryWriteBytes(writer[24..28], SampleRate);
        BitConverter.TryWriteBytes(writer[28..32], SampleRate * 2); // bytes per second
        BitConverter.TryWriteBytes(writer[32..34], (short)2);    // bytes per frame
        BitConverter.TryWriteBytes(writer[34..36], (short)16);   // bits per sample
        Ascii(writer[36..40], "data");
        BitConverter.TryWriteBytes(writer[40..44], data);
        for (var index = 0; index < pcm.Length; index++)
        {
            BitConverter.TryWriteBytes(writer[(44 + index * 2)..], pcm[index]);
        }
        return bytes;
    }

    /// <summary>The samples of a WAV this renderer wrote, so a committed file can be compared with a fresh render.</summary>
    public static short[] ReadPcm(ReadOnlySpan<byte> wav)
    {
        if (wav.Length < 44) throw new ArgumentException("Not a WAV file.", nameof(wav));
        var data = BitConverter.ToInt32(wav[40..44]);
        if (44 + data > wav.Length) throw new ArgumentException("The WAV's data chunk is longer than the file.", nameof(wav));
        var samples = new short[data / 2];
        for (var index = 0; index < samples.Length; index++)
        {
            samples[index] = BitConverter.ToInt16(wav[(44 + index * 2)..]);
        }
        return samples;
    }

    private static void Ascii(Span<byte> target, string text)
    {
        for (var index = 0; index < text.Length; index++) target[index] = (byte)text[index];
    }

    private static IReadOnlyList<Biquad> KWeighting()
    {
        // Stage 1, the head-related high shelf.
        var k = Math.Tan(Math.PI * 1681.974450955533 / SampleRate);
        const double q1 = 0.7071752369554196;
        var vh = Math.Pow(10.0, 3.999843853973347 / 20);
        var vb = Math.Pow(vh, 0.4996667741545416);
        var a0 = 1 + k / q1 + k * k;
        var shelf = new Biquad(
            (vh + vb * k / q1 + k * k) / a0,
            2 * (k * k - vh) / a0,
            (vh - vb * k / q1 + k * k) / a0,
            2 * (k * k - 1) / a0,
            (1 - k / q1 + k * k) / a0);

        // Stage 2, the revised low-frequency B-curve: a 38 Hz high pass.
        k = Math.Tan(Math.PI * 38.13547087602444 / SampleRate);
        const double q2 = 0.5003270373238773;
        a0 = 1 + k / q2 + k * k;
        var highPass = new Biquad(1, -2, 1, 2 * (k * k - 1) / a0, (1 - k / q2 + k * k) / a0);
        return [shelf, highPass];
    }

    private readonly record struct Biquad(double B0, double B1, double B2, double A1, double A2)
    {
        public double[] Run(double[] input)
        {
            double x1 = 0, x2 = 0, y1 = 0, y2 = 0;
            var output = new double[input.Length];
            for (var index = 0; index < input.Length; index++)
            {
                var x = input[index];
                var y = B0 * x + B1 * x1 + B2 * x2 - A1 * y1 - A2 * y2;
                output[index] = y;
                x2 = x1;
                x1 = x;
                y2 = y1;
                y1 = y;
            }
            return output;
        }
    }
}
