using System.Buffers.Binary;
using System.IO.Compression;

namespace Cadence.Capture;

/// <summary>
/// Writes a PNG from raw pixels. It exists so a capture is a real file written the same way on every machine, with no
/// image library and no encoder whose availability could differ between the runner and a desktop.
/// </summary>
public static class PngWriter
{
    private static readonly uint[] CrcTable = BuildCrcTable();

    /// <summary>Encodes 8-bit BGRA pixels, the layout a WinUI render target hands back.</summary>
    public static void WriteBgra(Stream stream, int width, int height, ReadOnlySpan<byte> bgra)
    {
        if (width <= 0 || height <= 0) throw new ArgumentOutOfRangeException(nameof(width), "A capture needs a positive size.");
        if (bgra.Length < width * height * 4) throw new ArgumentException("Not enough pixel data for the given size.", nameof(bgra));

        Span<byte> signature = [137, 80, 78, 71, 13, 10, 26, 10];
        stream.Write(signature);

        Span<byte> header = stackalloc byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header[..4], width);
        BinaryPrimitives.WriteInt32BigEndian(header.Slice(4, 4), height);
        header[8] = 8;   // bit depth
        header[9] = 6;   // colour type: truecolour with alpha
        header[10] = 0;  // deflate
        header[11] = 0;  // adaptive filtering
        header[12] = 0;  // no interlace
        WriteChunk(stream, "IHDR", header);

        using var raw = new MemoryStream(width * height * 4 + height);
        for (var y = 0; y < height; y++)
        {
            raw.WriteByte(0); // filter: none, so the file is decodable by anything without a filter implementation
            for (var x = 0; x < width; x++)
            {
                var i = ((y * width) + x) * 4;
                raw.WriteByte(bgra[i + 2]); // red
                raw.WriteByte(bgra[i + 1]); // green
                raw.WriteByte(bgra[i]);     // blue
                raw.WriteByte(bgra[i + 3]); // alpha
            }
        }

        using var compressed = new MemoryStream();
        using (var deflate = new ZLibStream(compressed, CompressionLevel.Optimal, leaveOpen: true))
        {
            raw.Position = 0;
            raw.CopyTo(deflate);
        }
        WriteChunk(stream, "IDAT", compressed.ToArray());
        WriteChunk(stream, "IEND", ReadOnlySpan<byte>.Empty);
    }

    private static void WriteChunk(Stream stream, string type, ReadOnlySpan<byte> data)
    {
        Span<byte> length = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(length, data.Length);
        stream.Write(length);

        Span<byte> typeBytes = stackalloc byte[4];
        for (var i = 0; i < 4; i++) typeBytes[i] = (byte)type[i];
        stream.Write(typeBytes);
        stream.Write(data);

        // The checksum covers the type then the data, in that order.
        var crc = Crc32(data, Crc32(typeBytes, 0xffffffffu)) ^ 0xffffffffu;
        Span<byte> crcBytes = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(crcBytes, crc);
        stream.Write(crcBytes);
    }

    private static uint Crc32(ReadOnlySpan<byte> data, uint crc)
    {
        foreach (var b in data) crc = CrcTable[(crc ^ b) & 0xff] ^ (crc >> 8);
        return crc;
    }

    private static uint[] BuildCrcTable()
    {
        var table = new uint[256];
        for (uint n = 0; n < 256; n++)
        {
            var c = n;
            for (var k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xedb88320u ^ (c >> 1) : c >> 1;
            table[n] = c;
        }
        return table;
    }
}
