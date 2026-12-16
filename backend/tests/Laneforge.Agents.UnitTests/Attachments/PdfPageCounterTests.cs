using System.IO.Compression;
using System.Text;
using Laneforge.Agents.Common.Attachments;

namespace Laneforge.Agents.UnitTests.Attachments;

public sealed class PdfPageCounterTests
{
    private readonly CountingBufferPool _pool = new();

    [Theory]
    [InlineData("<< /Type /Page >><< /Type/Page>><< /Type /Pages >>", 2)]
    [InlineData("<< /Type\r\n/Page /Parent 1 0 R >>", 1)]
    [InlineData("<< /Type /PageLabel >>", null)]
    [InlineData("", null)]
    public void Counts_plain_page_objects(string pdf, int? expected) =>
        PdfPageCounter.Count(Encoding.ASCII.GetBytes(pdf), _pool).Should().Be(expected);

    [Fact]
    public void Counts_pages_in_compressed_object_streams()
    {
        using var pdf = new MemoryStream();
        pdf.Write("<< /Type /Page >>\nstream\r\n"u8);
        using (var zlib = new ZLibStream(pdf, CompressionMode.Compress, leaveOpen: true))
        {
            zlib.Write("<< /Type /Page >><< /Type /Page >>"u8);
        }

        pdf.Write("\nendstream\nstream\nnot compressed\nendstream"u8);

        PdfPageCounter.Count(pdf.ToArray(), _pool).Should().Be(3);
    }

    [Fact]
    public void Missing_file_has_no_page_count() =>
        PdfPageCounter.Count(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")), _pool).Should().BeNull();
}
