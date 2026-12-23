using Laneforge.App.Media;

namespace Laneforge.App.UnitTests.Media;

public sealed class MediaTypesTests
{
    [Theory]
    [InlineData(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }, "image/png")]
    [InlineData(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 }, "image/jpeg")]
    [InlineData(new byte[] { 0x47, 0x49, 0x46, 0x38, 0x39, 0x61 }, "image/gif")]
    [InlineData(new byte[] { 0x52, 0x49, 0x46, 0x46, 0, 0, 0, 0, 0x57, 0x45, 0x42, 0x50 }, "image/webp")]
    [InlineData(new byte[] { 0x42, 0x4D, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 }, "image/bmp")]
    public void Image_type_follows_the_content_signature(byte[] content, string expected) =>
        MediaTypes.ForImage("image/tiff", "x.tiff", content).Should().Be(expected);

    [Fact]
    public void Image_falls_back_to_the_declared_image_type() =>
        MediaTypes.ForImage("image/svg+xml; charset=utf-8", "x", "<svg/>"u8).Should().Be("image/svg+xml");

    [Fact]
    public void Image_falls_back_to_the_extension() =>
        MediaTypes.ForImage(null, "x.avif", "data"u8).Should().Be("image/avif");

    [Fact]
    public void Image_is_unknown_when_nothing_identifies_an_image() =>
        MediaTypes.ForImage("text/html", "x.html", "<p>"u8).Should().Be(MediaTypes.Unknown);

    [Theory]
    [InlineData(null, "notes.MD", "text/markdown")]
    [InlineData(null, "archive.unknownext", MediaTypes.Unknown)]
    [InlineData("Application/PDF", "x.bin", "application/pdf")]
    [InlineData("application/octet-stream", "data.json", "application/json")]
    [InlineData(null, "App.tsx", "text/plain")]
    [InlineData(null, "main.py", "text/x-python")]
    [InlineData(null, "Program.cs", "text/plain")]
    [InlineData(null, "build.sh", "application/x-sh")]
    [InlineData(null, "Cargo.toml", "application/toml")]
    [InlineData(null, "schema.sql", "application/sql")]
    public void File_type_is_declared_or_from_the_extension(string? declared, string name, string expected) =>
        MediaTypes.ForFile(declared, name).Should().Be(expected);
}
