using Laneforge.App.Sessions.Share;

namespace Laneforge.App.UnitTests.Sessions;

public sealed class SharedFileMediaTypesTests
{
    [Theory]
    [InlineData("report.PDF", "application/pdf")]
    [InlineData("notes.md", "text/markdown")]
    [InlineData("archive.unknownext", "application/octet-stream")]
    [InlineData("noext", "application/octet-stream")]
    public void Media_type_follows_the_extension(string name, string expected) =>
        SharedFileMediaTypes.Of(name).Should().Be(expected);
}
