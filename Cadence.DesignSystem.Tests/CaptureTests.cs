using System.IO.Compression;
using Cadence.Capture;
using Xunit;

namespace Cadence.DesignSystem.Tests;

public class PngWriterTests
{
    private static byte[] Bgra(int width, int height, Func<int, int, (byte R, byte G, byte B, byte A)> pixel)
    {
        var data = new byte[width * height * 4];
        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var (r, g, b, a) = pixel(x, y);
                var i = ((y * width) + x) * 4;
                data[i] = b;
                data[i + 1] = g;
                data[i + 2] = r;
                data[i + 3] = a;
            }
        }
        return data;
    }

    [Fact]
    public void TheSignatureAndChunksAreWhereADecoderExpectsThem()
    {
        using var stream = new MemoryStream();
        PngWriter.WriteBgra(stream, 2, 2, Bgra(2, 2, (_, _) => (255, 0, 0, 255)));
        var bytes = stream.ToArray();

        Assert.Equal(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, bytes[..8]);
        Assert.Equal("IHDR", System.Text.Encoding.ASCII.GetString(bytes, 12, 4));
        Assert.Equal(2, System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(16, 4)));
        Assert.Equal(2, System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(20, 4)));
        Assert.Equal("IEND", System.Text.Encoding.ASCII.GetString(bytes, bytes.Length - 8, 4));
    }

    [Fact]
    public void EveryChunkCarriesACorrectChecksum()
    {
        using var stream = new MemoryStream();
        PngWriter.WriteBgra(stream, 3, 5, Bgra(3, 5, (x, y) => ((byte)(x * 40), (byte)(y * 30), 90, 255)));
        var bytes = stream.ToArray();

        var offset = 8;
        var chunks = 0;
        while (offset < bytes.Length)
        {
            var length = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(offset, 4));
            var typeAndData = bytes.AsSpan(offset + 4, 4 + length);
            var stored = System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(offset + 8 + length, 4));
            Assert.Equal(Crc(typeAndData), stored);
            offset += 12 + length;
            chunks++;
        }
        Assert.Equal(3, chunks);
    }

    [Fact]
    public void TheImageDataInflatesBackToThePixelsThatWentIn()
    {
        var pixels = Bgra(2, 1, (x, _) => x == 0 ? (R: (byte)10, G: (byte)20, B: (byte)30, A: (byte)255) : (R: (byte)40, G: (byte)50, B: (byte)60, A: (byte)128));
        using var stream = new MemoryStream();
        PngWriter.WriteBgra(stream, 2, 1, pixels);
        var bytes = stream.ToArray();

        // Find IDAT, inflate it, and read back rows: one filter byte then RGBA per pixel.
        var offset = 8;
        byte[]? data = null;
        while (offset < bytes.Length)
        {
            var length = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(offset, 4));
            var type = System.Text.Encoding.ASCII.GetString(bytes, offset + 4, 4);
            if (type == "IDAT") data = bytes.AsSpan(offset + 8, length).ToArray();
            offset += 12 + length;
        }
        Assert.NotNull(data);
        using var inflated = new MemoryStream();
        using (var zlib = new ZLibStream(new MemoryStream(data!), CompressionMode.Decompress)) zlib.CopyTo(inflated);
        var raw = inflated.ToArray();
        Assert.Equal(1 + 2 * 4, raw.Length);
        Assert.Equal(0, raw[0]);
        Assert.Equal(new byte[] { 10, 20, 30, 255, 40, 50, 60, 128 }, raw[1..]);
    }

    [Fact]
    public void ASizeThatDoesNotMatchThePixelsIsRefused()
    {
        using var stream = new MemoryStream();
        Assert.Throws<ArgumentException>(() => PngWriter.WriteBgra(stream, 4, 4, new byte[8]));
        Assert.Throws<ArgumentOutOfRangeException>(() => PngWriter.WriteBgra(stream, 0, 4, new byte[16]));
    }

    private static uint Crc(ReadOnlySpan<byte> data)
    {
        var crc = 0xffffffffu;
        foreach (var b in data)
        {
            crc ^= b;
            for (var k = 0; k < 8; k++) crc = (crc & 1) != 0 ? 0xedb88320u ^ (crc >> 1) : crc >> 1;
        }
        return crc ^ 0xffffffffu;
    }
}

public class PixelCheckTests
{
    private static byte[] Fill(int width, int height, byte r, byte g, byte b, byte a = 255)
    {
        var data = new byte[width * height * 4];
        for (var i = 0; i < width * height; i++)
        {
            data[i * 4] = b; data[i * 4 + 1] = g; data[i * 4 + 2] = r; data[i * 4 + 3] = a;
        }
        return data;
    }

    [Fact]
    public void AFlatCaptureFails()
    {
        var result = PixelCheck.Check(8, 8, Fill(8, 8, 39, 39, 45));
        Assert.False(result.Passed);
        Assert.Contains("flat", result.Reason);
    }

    [Fact]
    public void ADrawnCapturePassesAndSaysHowMuchWasDrawn()
    {
        var data = Fill(10, 10, 39, 39, 45);
        for (var i = 0; i < 20; i++) { data[i * 4] = 247; data[i * 4 + 1] = 245; data[i * 4 + 2] = 251; }
        var result = PixelCheck.Check(10, 10, data);
        Assert.True(result.Passed);
        Assert.Equal(0.2, result.InkFraction, 3);
        Assert.True(result.DistinctColours >= 2);
    }

    [Fact]
    public void ATrifleOfInkFails()
    {
        // One pixel in a 100x100 render is not a drawing; it is a stray pixel that must not pass as one.
        var data = Fill(100, 100, 39, 39, 45);
        data[0] = 255;
        var result = PixelCheck.Check(100, 100, data);
        Assert.False(result.Passed);
        Assert.Contains("differs from its background", result.Reason);
    }
}
