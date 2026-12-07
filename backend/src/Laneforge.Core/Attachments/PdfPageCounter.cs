using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;

namespace Laneforge.Core.Attachments;

internal static partial class PdfPageCounter
{
    private const int MaxInflatedBytes = 64 * 1024 * 1024;

    private static readonly byte[] StreamStart = "stream"u8.ToArray();
    private static readonly byte[] StreamEnd = "endstream"u8.ToArray();

    public static int? Count(string filePath)
    {
        try
        {
            return Count(File.ReadAllBytes(filePath));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    public static int? Count(byte[] pdf)
    {
        var pages = CountPages(pdf);
        var inflatedBudget = MaxInflatedBytes;
        foreach (var stream in Streams(pdf))
        {
            if (Inflate(stream, ref inflatedBudget) is { } inflated)
            {
                pages += CountPages(inflated);
            }
        }

        return pages > 0 ? pages : null;
    }

    private static int CountPages(byte[] bytes) => PageObject().Count(Encoding.Latin1.GetString(bytes));

    private static IEnumerable<ReadOnlyMemory<byte>> Streams(byte[] pdf)
    {
        var position = 0;
        while (true)
        {
            var start = pdf.AsSpan(position).IndexOf(StreamStart);
            if (start < 0)
            {
                yield break;
            }

            var dataStart = position + start + StreamStart.Length;
            if (dataStart < pdf.Length && pdf[dataStart] == '\r')
            {
                dataStart++;
            }

            if (dataStart < pdf.Length && pdf[dataStart] == '\n')
            {
                dataStart++;
            }

            var end = pdf.AsSpan(dataStart).IndexOf(StreamEnd);
            if (end < 0)
            {
                yield break;
            }

            yield return pdf.AsMemory(dataStart, end);
            position = dataStart + end + StreamEnd.Length;
        }
    }

    private static byte[]? Inflate(ReadOnlyMemory<byte> data, ref int budget)
    {
        if (budget <= 0 || data.Length < 2)
        {
            return null;
        }

        try
        {
            using var input = new MemoryStream(data.ToArray());
            using var zlib = new ZLibStream(input, CompressionMode.Decompress);
            using var output = new MemoryStream();
            var buffer = new byte[16384];
            int read;
            while ((read = zlib.Read(buffer)) > 0)
            {
                output.Write(buffer, 0, read);
                if (output.Length > budget)
                {
                    budget = 0;
                    return null;
                }
            }

            budget -= (int)output.Length;
            return output.ToArray();
        }
        catch (InvalidDataException)
        {
            return null;
        }
    }

    [GeneratedRegex(@"/Type\s*/Page(?![a-zA-Z])", RegexOptions.CultureInvariant)]
    private static partial Regex PageObject();
}
