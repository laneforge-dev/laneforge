using Laneforge.Cli.Features.Radar;
using Laneforge.Cli.Features.Radar.Models;

namespace Laneforge.Cli.IntegrationTests.Features;

public sealed class RadarPrinterTests
{
    [Fact]
    public void Print_Should_WriteLanesAndOverlaps()
    {
        var output = new RadarOutput(
            "main",
            "0123456789abcdef",
            DateTimeOffset.UnixEpoch,
            [new RadarLaneOutput("one", "branch", 2, 1, 3, true), new RadarLaneOutput("two", "worktree", 1, 0, 1, false)],
            [new RadarOverlapOutput("src/App.cs", ["one", "two"])],
            null);
        var writer = new StringWriter { NewLine = "\n" };

        new RadarPrinter().Print(output, writer);

        writer.ToString().Should().Be(
            """
            Base: main (01234567)
            LANE	KIND	AHEAD	BEHIND	FILES	DIRTY
            one	branch	2	1	3	yes
            two	worktree	1	0	1	no
            OVERLAPS
            src/App.cs	one, two

            """.ReplaceLineEndings("\n"));
    }

    [Fact]
    public void Print_Should_SayNoOverlaps_When_OverlapsAreEmpty()
    {
        var output = new RadarOutput("trunk", "abc", DateTimeOffset.UnixEpoch, [], [], null);
        var writer = new StringWriter { NewLine = "\n" };

        new RadarPrinter().Print(output, writer);

        writer.ToString().Should().Be("Base: trunk (abc)\nLANE\tKIND\tAHEAD\tBEHIND\tFILES\tDIRTY\nNo overlaps.\n");
    }
}
