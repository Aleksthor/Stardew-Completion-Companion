using System.Buffers.Binary;
using System.Text;
using Microsoft.Xna.Framework.Content;

namespace StardewTracker.Core.GameFiles;

/// <summary>
/// A picture read from one of the game's .xnb files, which is what Unity would call an asset bundle
/// with a single texture in it. Pixels are red, green, blue, alpha, with the alpha already multiplied in.
/// </summary>
public sealed record GameTexture(int Width, int Height, byte[] Pixels)
{
    private const int LzxFlag = 0x80;
    private const int Lz4Flag = 0x40;
    private const int MaxSize = 256 * 1024 * 1024;

    /// <exception cref="InvalidDataException">The file isn't a picture this can read.</exception>
    public static GameTexture Read(byte[] file)
    {
        try
        {
            return ReadContent(Unpack(file));
        }
        catch (Exception error) when (error is EndOfStreamException or IndexOutOfRangeException
            or ArgumentException or FormatException)
        {
            throw new InvalidDataException("The game file is damaged or in an unknown format.", error);
        }
    }

    private static byte[] Unpack(byte[] file)
    {
        // Header: "XNB", platform, version, flags, file size and, when compressed, the unpacked size.
        if (file.Length < 14 || file[0] != 'X' || file[1] != 'N' || file[2] != 'B')
            throw new InvalidDataException("This isn't a game content file.");

        var flags = file[5];
        if ((flags & (LzxFlag | Lz4Flag)) == 0)
            return file[10..];

        var size = BinaryPrimitives.ReadInt32LittleEndian(file.AsSpan(10));
        if (size is < 0 or > MaxSize)
            throw new InvalidDataException("The game file has an impossible size.");

        return (flags & LzxFlag) != 0 ? UnpackLzx(file, 14, size) : Lz4.Unpack(file.AsSpan(14), size);
    }

    private static byte[] UnpackLzx(byte[] file, int position, int size)
    {
        var decoder = new LzxDecoder(16);
        using var input = new MemoryStream(file);
        using var output = new MemoryStream(size);

        while (output.Length < size && position + 2 <= file.Length)
        {
            // Each block unpacks to 32 KB, unless it starts with 0xFF and gives its own size.
            var unpackedLength = 0x8000;
            if (file[position] == 0xFF)
            {
                unpackedLength = BinaryPrimitives.ReadUInt16BigEndian(file.AsSpan(position + 1));
                position += 3;
            }

            var length = BinaryPrimitives.ReadUInt16BigEndian(file.AsSpan(position));
            position += 2;
            if (length == 0 || unpackedLength == 0)
                break;

            input.Position = position;
            decoder.Decompress(input, length, output, unpackedLength);
            position += length;
        }

        if (output.Length != size)
            throw new InvalidDataException("The game file didn't unpack to its full size.");
        return output.ToArray();
    }

    private static GameTexture ReadContent(byte[] content)
    {
        using var reader = new BinaryReader(new MemoryStream(content), Encoding.UTF8);

        var typeCount = reader.Read7BitEncodedInt();
        var types = new List<string>();
        for (var i = 0; i < typeCount; i++)
        {
            types.Add(reader.ReadString());
            reader.ReadInt32();
        }

        reader.Read7BitEncodedInt(); // Shared resources, which a texture has none of.
        var type = reader.Read7BitEncodedInt();
        if (type < 1 || type > types.Count || !types[type - 1].Contains("Texture2DReader"))
            throw new InvalidDataException("The game file isn't a picture.");

        var format = reader.ReadInt32();
        var width = reader.ReadInt32();
        var height = reader.ReadInt32();
        reader.ReadInt32(); // Smaller copies, which come after the full picture.
        var length = reader.ReadInt32();

        // Format 0 is plain color, four bytes per pixel.
        if (format != 0 || width <= 0 || height <= 0 || length != (long)width * height * 4)
            throw new InvalidDataException("The game file's picture format isn't supported.");

        var pixels = reader.ReadBytes(length);
        if (pixels.Length != length)
            throw new InvalidDataException("The game file's picture is cut off.");
        return new GameTexture(width, height, pixels);
    }
}
