using System.IO.Compression;
using System.Text;

namespace Laneforge.Core.UnitTests.Fakes;

internal static class TestPdf
{
    public static byte[] WithPages(int pages, bool compressPageObjects = false)
    {
        var pageObjects = new StringBuilder();
        for (var page = 0; page < pages; page++)
        {
            pageObjects.Append($"{page + 3} 0 obj\n<< /Type /Page /Parent 2 0 R >>\nendobj\n");
        }

        var builder = new MemoryStream();
        Write(builder, "%PDF-1.7\n1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");
        Write(builder, $"2 0 obj\n<< /Type /Pages /Count {pages} >>\nendobj\n");
        if (compressPageObjects)
        {
            var compressed = Compress(Encoding.Latin1.GetBytes(pageObjects.ToString()));
            Write(builder, $"9 0 obj\n<< /Type /ObjStm /Filter /FlateDecode /Length {compressed.Length} >>\nstream\n");
            builder.Write(compressed);
            Write(builder, "\nendstream\nendobj\n");
        }
        else
        {
            Write(builder, pageObjects.ToString());
        }

        Write(builder, "%%EOF\n");
        return builder.ToArray();
    }

    private static byte[] Compress(byte[] data)
    {
        using var output = new MemoryStream();
        using (var zlib = new ZLibStream(output, CompressionLevel.Fastest))
        {
            zlib.Write(data);
        }

        return output.ToArray();
    }

    private static void Write(Stream stream, string text) => stream.Write(Encoding.Latin1.GetBytes(text));
}
