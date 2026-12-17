using Laneforge.App.Attachments;

namespace Laneforge.App.UnitTests.Attachments;

public sealed class AttachmentMediaTypesTests
{
    [Theory]
    [InlineData(null, "report.pdf", AttachmentMediaTypes.Pdf)]
    [InlineData("", "shot.WEBP", "image/webp")]
    [InlineData("application/octet-stream", "photo.jpeg", "image/jpeg")]
    [InlineData(null, "logs.unknownext", AttachmentMediaTypes.Unknown)]
    [InlineData("Image/PNG; charset=binary", "x.bin", "image/png")]
    [InlineData("text/plain", "notes.pdf", "text/plain")]
    public void Media_type_prefers_the_declared_type_then_the_extension(string? declared, string name, string expected) =>
        AttachmentMediaTypes.Resolve(declared, name).Should().Be(expected);

    [Theory]
    [InlineData("image/png", true)]
    [InlineData("IMAGE/JPEG", true)]
    [InlineData("image/gif", true)]
    [InlineData("image/webp", true)]
    [InlineData("image/heic", false)]
    [InlineData("application/pdf", false)]
    public void Only_native_images_are_images(string mediaType, bool expected) =>
        AttachmentMediaTypes.IsNativeImage(mediaType).Should().Be(expected);

    [Theory]
    [InlineData("application/pdf", true)]
    [InlineData("Application/PDF", true)]
    [InlineData("image/png", false)]
    public void Pdf_is_detected_ignoring_case(string mediaType, bool expected) =>
        AttachmentMediaTypes.IsPdf(mediaType).Should().Be(expected);
}
