using Laneforge.Core.Media;

namespace Laneforge.Core.UnitTests.Tests.Media;

public sealed class MediaTypesTests
{
    [Theory]
    [InlineData(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }, "image/png")]
    [InlineData(new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 }, "image/jpeg")]
    [InlineData(new byte[] { 0x47, 0x49, 0x46, 0x38, 0x39, 0x61 }, "image/gif")]
    public void ForImage_Should_UseContentSignature_When_DeclaredTypeDiffers(byte[] content, string expected) =>
        MediaTypes.ForImage("image/webp", "x.webp", content).Should().Be(expected);

    [Fact]
    public void ForImage_Should_FallBackToDeclaredImageType_When_SignatureIsUnknown() =>
        MediaTypes.ForImage("image/svg+xml; charset=utf-8", "x", "<svg/>"u8).Should().Be("image/svg+xml");

    [Fact]
    public void ForImage_Should_ReturnUnknown_When_NothingIdentifiesAnImage() =>
        MediaTypes.ForImage("text/html", "x.html", "<p>"u8).Should().Be(MediaTypes.Unknown);

    [Theory]
    [InlineData(null, "notes.MD", "text/markdown")]
    [InlineData(null, "archive.unknownext", MediaTypes.Unknown)]
    [InlineData("Application/PDF", "x.bin", "application/pdf")]
    public void ForFile_Should_ResolveDeclaredOrExtensionType(string? declared, string name, string expected) =>
        MediaTypes.ForFile(declared, name).Should().Be(expected);
}
