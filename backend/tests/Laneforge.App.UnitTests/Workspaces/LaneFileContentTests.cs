using System.Text;
using Laneforge.App.Workspaces.Lanes.Files;

namespace Laneforge.App.UnitTests.Workspaces;

public sealed class LaneFileContentTests
{
    [Fact]
    public void Text_is_decoded()
    {
        var content = LaneFileContent.FromBytes("hello"u8, default);

        content.Text.Should().Be("hello");
        content.IsBinary.Should().BeFalse();
    }

    [Fact]
    public void A_nul_byte_marks_the_file_binary()
    {
        LaneFileContent.FromBytes([0x41, 0x00, 0x42], default).IsBinary.Should().BeTrue();
    }

    [Fact]
    public void Files_over_the_limit_are_too_large()
    {
        var content = LaneFileContent.FromBytes(new byte[LaneFileContent.MaximumLength + 1], default);

        content.IsTooLarge.Should().BeTrue();
        content.Text.Should().BeNull();
    }

    [Fact]
    public void One_binary_side_hides_both_texts()
    {
        var text = LaneFileContent.FromBytes(Encoding.UTF8.GetBytes("a"), default);
        var binary = LaneFileContent.FromBytes([0], default);

        var view = LaneFileContent.Classify(text, binary);

        view.IsBinary.Should().BeTrue();
        view.Original.Should().BeNull();
        view.Modified.Should().BeNull();
    }

    [Fact]
    public void Added_files_have_no_original()
    {
        var view = LaneFileContent.Classify(null, LaneFileContent.FromBytes("new"u8, default));

        view.Original.Should().BeNull();
        view.Modified.Should().Be("new");
    }
}
