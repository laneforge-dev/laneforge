using System.IO.Compression;

namespace Laneforge.Agents.Common.Attachments;

internal static class PdfPageCounter
{
    private const int MaxInflatedBytes = 64 * 1024 * 1024;
    private const int InflateChunk = 16 * 1024;

    public static int? Count(string filePath, IBufferPool pool)
    {
        try
        {
            using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, bufferSize: 0, FileOptions.SequentialScan);
            var length = stream.Length;
            if (length > int.MaxValue)
            {
                return null;
            }

            using var buffer = pool.Rent<byte>((int)length);
            while (true)
            {
                var memory = buffer.GetSpan(InflateChunk);
                var read = stream.Read(memory);
                if (read == 0)
                {
                    break;
                }

                buffer.Advance(read);
            }

            return Count(buffer.WrittenSpan, pool);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    public static int? Count(ReadOnlySpan<byte> pdf, IBufferPool pool)
    {
        var pages = CountPages(pdf);
        var budget = MaxInflatedBytes;
        var position = 0;
        while (budget > 0)
        {
            var start = pdf[position..].IndexOf("stream"u8);
            if (start < 0)
            {
                break;
            }

            var dataStart = position + start + 6;
            if (dataStart < pdf.Length && pdf[dataStart] == (byte)'\r')
            {
                dataStart++;
            }

            if (dataStart < pdf.Length && pdf[dataStart] == (byte)'\n')
            {
                dataStart++;
            }

            var end = pdf[dataStart..].IndexOf("endstream"u8);
            if (end < 0)
            {
                break;
            }

            pages += InflatedPages(pdf.Slice(dataStart, end), pool, ref budget);
            position = dataStart + end + 9;
        }

        return pages > 0 ? pages : null;
    }

    public static int CountPages(ReadOnlySpan<byte> bytes)
    {
        var count = 0;
        var position = 0;
        while (true)
        {
            var index = bytes[position..].IndexOf("/Type"u8);
            if (index < 0)
            {
                return count;
            }

            var cursor = position + index + 5;
            while (cursor < bytes.Length && IsWhitespace(bytes[cursor]))
            {
                cursor++;
            }

            if (bytes[cursor..].StartsWith("/Page"u8))
            {
                var after = cursor + 5;
                if (after >= bytes.Length || !char.IsAsciiLetter((char)bytes[after]))
                {
                    count++;
                }
            }

            position = position + index + 5;
        }
    }

    private static unsafe int InflatedPages(ReadOnlySpan<byte> data, IBufferPool pool, ref int budget)
    {
        if (data.Length < 2)
        {
            return 0;
        }

        using var output = pool.Rent<byte>(InflateChunk);
        try
        {
            fixed (byte* pointer = data)
            {
                using var input = new UnmanagedMemoryStream(pointer, data.Length);
                using var zlib = new ZLibStream(input, CompressionMode.Decompress);
                while (true)
                {
                    var span = output.GetSpan(InflateChunk);
                    var read = zlib.Read(span);
                    if (read == 0)
                    {
                        break;
                    }

                    output.Advance(read);
                    if (output.Length > budget)
                    {
                        budget = 0;
                        return 0;
                    }
                }
            }
        }
        catch (InvalidDataException)
        {
            return 0;
        }

        budget -= output.Length;
        return CountPages(output.WrittenSpan);
    }

    private static bool IsWhitespace(byte value) => value is (byte)' ' or (byte)'\t' or (byte)'\r' or (byte)'\n' or (byte)'\f' or 0;
}
