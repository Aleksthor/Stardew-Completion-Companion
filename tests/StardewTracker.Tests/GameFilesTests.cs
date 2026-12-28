using System.Buffers.Binary;
using StardewTracker.Core.GameFiles;
using Xunit;

namespace StardewTracker.Tests;

public sealed class GameFilesTests
{
    // Bigger than 64 KB, so that LZX needs several of its 32 KB blocks.
    private const int Width = 160;
    private const int Height = 120;

    private static readonly byte[] Pixels =
        Enumerable.Range(0, Width * Height * 4).Select(i => (byte)(i * 31 + i / 256)).ToArray();

    [Fact]
    public void ReadsAnUncompressedPicture() => AssertReads(MakeFile(0, Content()));

    [Fact]
    public void ReadsAnLz4Picture() => AssertReads(MakeFile(0x40, PackLz4(Content()), Content().Length));

    [Fact]
    public void ReadsAnLzxPicture() => AssertReads(MakeFile(0x80, PackLzx(Content()), Content().Length));

    [Fact]
    public void Lz4RepeatsWhatItAlreadyWrote()
    {
        // Two plain bytes, then six more from two bytes back, then one plain byte.
        byte[] packed = [0x22, 1, 2, 2, 0, 0x10, 9];

        Assert.Equal([1, 2, 1, 2, 1, 2, 1, 2, 9], Lz4.Unpack(packed, 9));
    }

    [Fact]
    public void ADamagedFileIsReportedAsOne()
    {
        Assert.Throws<InvalidDataException>(() => GameTexture.Read([1, 2, 3]));
        Assert.Throws<InvalidDataException>(() => GameTexture.Read(MakeFile(0, Content()[..500])));
        Assert.Throws<InvalidDataException>(() => GameTexture.Read(MakeFile(0x40, PackLz4(Content())[..500], Content().Length)));
        Assert.Throws<InvalidDataException>(() => GameTexture.Read(MakeFile(0x80, PackLzx(Content())[..500], Content().Length)));
    }

    [Fact]
    public void FindsEverySteamLibrary()
    {
        const string file = """
            "libraryfolders"
            {
                "0" { "path"  "C:\\Program Files (x86)\\Steam"  "label" "" }
                "1" { "path"  "D:\\Games"  "label" "" }
            }
            """;

        Assert.Equal([@"C:\Program Files (x86)\Steam", @"D:\Games"], SteamLibraries.ReadPaths(file));
    }

    private static void AssertReads(byte[] file)
    {
        var texture = GameTexture.Read(file);

        Assert.Equal((Width, Height), (texture.Width, texture.Height));
        Assert.Equal(Pixels, texture.Pixels);
    }

    private static byte[] Content()
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write7BitEncodedInt(1);
        writer.Write("Microsoft.Xna.Framework.Content.Texture2DReader, Microsoft.Xna.Framework.Graphics");
        writer.Write(0);
        writer.Write7BitEncodedInt(0);
        writer.Write7BitEncodedInt(1);
        foreach (var number in new[] { 0, Width, Height, 1, Pixels.Length })
            writer.Write(number);
        writer.Write(Pixels);
        return stream.ToArray();
    }

    private static byte[] MakeFile(byte flags, byte[] body, int? unpackedSize = null)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write("XNBw"u8);
        writer.Write((byte)5);
        writer.Write(flags);
        writer.Write(body.Length + (unpackedSize is null ? 10 : 14));
        if (unpackedSize is { } size)
            writer.Write(size);
        writer.Write(body);
        return stream.ToArray();
    }

    /// <summary>Stores everything as plain bytes, which is valid LZ4.</summary>
    private static byte[] PackLz4(byte[] content)
    {
        var packed = new List<byte> { 0xF0 };
        var rest = content.Length - 15;
        for (; rest >= 255; rest -= 255)
            packed.Add(255);
        packed.Add((byte)rest);
        return [.. packed, .. content];
    }

    /// <summary>Stores everything as one uncompressed LZX block, cut into the 32 KB pieces that .xnb files use.</summary>
    private static byte[] PackLzx(byte[] content)
    {
        const int pieceSize = 0x8000;
        using var stream = new MemoryStream();
        for (var start = 0; start < content.Length; start += pieceSize)
        {
            var piece = content.AsSpan(start, Math.Min(pieceSize, content.Length - start)).ToArray();
            byte[] header = [];
            if (start == 0)
            {
                // One zero bit, block type 3 in three bits, the size in 24 bits, then three offsets.
                header = new byte[16];
                var bits = (3u << 28) | ((uint)content.Length << 4);
                BinaryPrimitives.WriteUInt16LittleEndian(header, (ushort)(bits >> 16));
                BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(2), (ushort)bits);
                header[4] = header[8] = header[12] = 1;
            }

            var length = header.Length + piece.Length;
            if (piece.Length < pieceSize)
                stream.Write([0xFF, (byte)(piece.Length >> 8), (byte)piece.Length]);
            stream.Write([(byte)(length >> 8), (byte)length]);
            stream.Write(header);
            stream.Write(piece);
        }

        return stream.ToArray();
    }
}
