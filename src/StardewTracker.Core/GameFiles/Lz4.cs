namespace StardewTracker.Core.GameFiles;

/// <summary>Unpacks LZ4 blocks, one of the two ways game content can be compressed.</summary>
internal static class Lz4
{
    public static byte[] Unpack(ReadOnlySpan<byte> input, int size)
    {
        var output = new byte[size];
        var read = 0;
        var written = 0;

        while (written < size)
        {
            // Each step copies some bytes as they are, then repeats some that were already written.
            int token = input[read++];
            var plain = ReadLength(input, ref read, token >> 4);
            input.Slice(read, plain).CopyTo(output.AsSpan(written));
            read += plain;
            written += plain;
            if (written >= size)
                break;

            var distance = input[read] | input[read + 1] << 8;
            read += 2;
            var repeat = ReadLength(input, ref read, token & 15) + 4;
            if (distance == 0 || distance > written || repeat > size - written)
                throw new InvalidDataException("The game file's compressed data is damaged.");

            // One at a time, because the repeated part can overlap what is being written.
            for (var i = 0; i < repeat; i++, written++)
                output[written] = output[written - distance];
        }

        return output;
    }

    private static int ReadLength(ReadOnlySpan<byte> input, ref int read, int length)
    {
        if (length != 15)
            return length;

        byte more;
        do
        {
            more = input[read++];
            length += more;
        }
        while (more == 255);
        return length;
    }
}
