using System.Globalization;
using Laneforge.Cli.Commands.Radar.Models;

namespace Laneforge.Cli.Commands.Radar;

[SingletonService(typeof(IOutputPrinter<RadarOutput>))]
internal sealed class RadarPrinter : IOutputPrinter<RadarOutput>
{
    private static readonly string[] LaneHeader = ["LANE", "KIND", "AHEAD", "BEHIND", "FILES", "DIRTY"];

    public void Print(RadarOutput output, TextWriter writer)
    {
        writer.WriteLine($"Base: {output.BaseBranch} ({Short(output.BaseCommit)})");
        TextTable.Write(writer, LaneHeader, output.Lanes.Select(lane => (IReadOnlyList<string>)
        [
            lane.Name,
            lane.Kind,
            lane.AheadBy.ToString(CultureInfo.InvariantCulture),
            lane.BehindBy.ToString(CultureInfo.InvariantCulture),
            lane.FileCount.ToString(CultureInfo.InvariantCulture),
            lane.Dirty ? "yes" : "no"
        ]));

        if (output.Overlaps.Count == 0)
        {
            writer.WriteLine("No overlaps.");
            return;
        }

        writer.WriteLine("OVERLAPS");
        TextTable.Write(writer, null, output.Overlaps.Select(overlap => (IReadOnlyList<string>)
            [overlap.Path, string.Join(", ", overlap.Lanes)]));
    }

    private static string Short(string value) => value.Length <= 8 ? value : value[..8];
}
