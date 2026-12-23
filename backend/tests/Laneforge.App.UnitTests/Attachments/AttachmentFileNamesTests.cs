using Laneforge.App.Attachments;

namespace Laneforge.App.UnitTests.Attachments;

public sealed class AttachmentFileNamesTests
{
    [Theory]
    [InlineData("shot.png", "shot.png")]
    [InlineData("../../etc/passwd", "passwd")]
    [InlineData(@"C:\Users\me\shot.png", "shot.png")]
    [InlineData("..", "attachment")]
    [InlineData("", "attachment")]
    [InlineData("   ", "attachment")]
    [InlineData("a:b*c?.txt", "a_b_c_.txt")]
    [InlineData("a<b>c|d\".txt", "a_b_c_d_.txt")]
    [InlineData("tab\there.txt", "tab_here.txt")]
    [InlineData("notes.txt. ", "notes.txt")]
    [InlineData(".hidden", "hidden")]
    public void Unsafe_names_are_sanitized(string name, string expected) =>
        AttachmentFileNames.Sanitize(name).Should().Be(expected);

    [Fact]
    public void Missing_name_falls_back() =>
        AttachmentFileNames.Sanitize(null).Should().Be("attachment");

    [Fact]
    public void Long_name_is_shortened_and_keeps_its_extension()
    {
        var sanitized = AttachmentFileNames.Sanitize(new string('a', 300) + ".txt");

        sanitized.Should().HaveLength(AttachmentLimits.MaxNameLength).And.EndWith(".txt");
    }

    [Fact]
    public void Long_extension_is_not_kept()
    {
        var sanitized = AttachmentFileNames.Sanitize("name." + new string('x', 200));

        sanitized.Should().HaveLength(AttachmentLimits.MaxNameLength).And.StartWith("name.");
    }
}
