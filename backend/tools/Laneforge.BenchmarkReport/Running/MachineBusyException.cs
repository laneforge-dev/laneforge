using System.Globalization;

namespace Laneforge.BenchmarkReport.Running;

internal sealed class MachineBusyException(double load, double maxLoad, string side)
    : BenchmarkReportException(
        LaneforgeErrorKind.Unavailable,
        "Machine is busy",
        BenchmarkReportErrorCodes.MachineBusy,
        string.Create(CultureInfo.InvariantCulture, $"CPU load {load:P0} before the {side} side is above {maxLoad:P0}; stopped."))
{
    public double Load { get; } = load;

    public double MaxLoad { get; } = maxLoad;

    public string Side { get; } = side;

    public override IReadOnlyDictionary<string, string> Values => new ErrorValues
    {
        { "load", Load },
        { "maxLoad", MaxLoad },
        { "side", Side }
    };
}
