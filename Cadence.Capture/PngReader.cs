using System.IO.Compression;

namespace Cadence.Capture;

/// <summary>
/// Reads a PNG back into pixels, which the Tempo comparison needs because its references are the Mac's own PNG files.
///
/// It covers what those files are - eight bits a channel, RGB or RGBA, no interlacing - and refuses anything else by name
/// rather than guessing, so a reference that changes shape fails loudly instead of comparing nonsense.
/// </summary>
public static class PngReader
{
    /// <summary>A decoded image: width, height and RGBA rows, four bytes a pixel.</summary>
    public sealed record Image(int Width, int Height, byte[] Rgba)
    {
        /// <summary>The colour at a pixel, without its alpha.</summary>
        public (byte R, byte G, byte B, byte A) At(int x, int y)
        {
            var at = ((y * Width) + x) * 4;
            return (Rgba[at], Rgba[at + 1], Rgba[at + 2], Rgba[at + 3]);
        }
    }

    public static Image Read(byte[] png)
    {
        ArgumentNullException.ThrowIfNull(png);
        if (png.Length < 8 || png[0] != 0x89 || png[1] != 0x50 || png[2] != 0x4E || png[3] != 0x47)
        {
            throw new InvalidDataException("not a PNG");
        }

        var (width, height, channels) = (0, 0, 0);
        var idat = new MemoryStream();
        var position = 8;
        while (position + 8 <= png.Length)
        {
            var length = (png[position] << 24) | (png[position + 1] << 16) | (png[position + 2] << 8) | png[position + 3];
            var type = System.Text.Encoding.ASCII.GetString(png, position + 4, 4);
            var data = new ReadOnlySpan<byte>(png, position + 8, length);
            switch (type)
            {
                case "IHDR":
                    width = (data[0] << 24) | (data[1] << 16) | (data[2] << 8) | data[3];
                    height = (data[4] << 24) | (data[5] << 16) | (data[6] << 8) | data[7];
                    var depth = data[8];
                    var colourType = data[9];
                    var interlace = data[12];
                    if (depth != 8) throw new InvalidDataException($"a PNG at {depth} bits a channel is not read here");
                    if (interlace != 0) throw new InvalidDataException("an interlaced PNG is not read here");
                    channels = colourType switch
                    {
                        2 => 3,
                        6 => 4,
                        _ => throw new InvalidDataException($"a PNG of colour type {colourType} is not read here"),
                    };
                    break;
                case "IDAT":
                    idat.Write(data);
                    break;
                case "IEND":
                    position = png.Length;
                    break;
            }
            position += 12 + length;
        }

        if (width <= 0 || height <= 0) throw new InvalidDataException("the PNG has no size");

        idat.Position = 0;
        using var inflate = new ZLibStream(idat, CompressionMode.Decompress);
        var stride = width * channels;
        var raw = new byte[height * (stride + 1)];
        var read = 0;
        while (read < raw.Length)
        {
            var got = inflate.Read(raw, read, raw.Length - read);
            if (got <= 0) break;
            read += got;
        }
        if (read < raw.Length) throw new InvalidDataException("the PNG's data is short");

        var pixels = new byte[width * height * 4];
        var previous = new byte[stride];
        for (var y = 0; y < height; y++)
        {
            var filter = raw[y * (stride + 1)];
            var line = new byte[stride];
            Array.Copy(raw, (y * (stride + 1)) + 1, line, 0, stride);
            Unfilter(filter, line, previous, channels);
            for (var x = 0; x < width; x++)
            {
                var source = x * channels;
                var at = ((y * width) + x) * 4;
                pixels[at] = line[source];
                pixels[at + 1] = line[source + 1];
                pixels[at + 2] = line[source + 2];
                pixels[at + 3] = channels == 4 ? line[source + 3] : (byte)255;
            }
            previous = line;
        }

        return new Image(width, height, pixels);
    }

    private static void Unfilter(byte filter, byte[] line, byte[] previous, int channels)
    {
        switch (filter)
        {
            case 0:
                return;
            case 1:
                for (var i = channels; i < line.Length; i++) line[i] = (byte)(line[i] + line[i - channels]);
                return;
            case 2:
                for (var i = 0; i < line.Length; i++) line[i] = (byte)(line[i] + previous[i]);
                return;
            case 3:
                for (var i = 0; i < line.Length; i++)
                {
                    var left = i >= channels ? line[i - channels] : 0;
                    line[i] = (byte)(line[i] + ((left + previous[i]) >> 1));
                }
                return;
            case 4:
                for (var i = 0; i < line.Length; i++)
                {
                    var a = i >= channels ? line[i - channels] : 0;
                    var b = previous[i];
                    var c = i >= channels ? previous[i - channels] : 0;
                    var p = a + b - c;
                    var pa = Math.Abs(p - a);
                    var pb = Math.Abs(p - b);
                    var pc = Math.Abs(p - c);
                    var predictor = pa <= pb && pa <= pc ? a : pb <= pc ? b : c;
                    line[i] = (byte)(line[i] + predictor);
                }
                return;
            default:
                throw new InvalidDataException($"PNG filter {filter} is not one of the five");
        }
    }
}
