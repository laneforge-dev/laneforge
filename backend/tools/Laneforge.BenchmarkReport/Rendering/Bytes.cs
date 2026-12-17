using System.Globalization;

namespace Laneforge.BenchmarkReport.Rendering;

internal static class Bytes
{
    public static string Format(long bytes) => bytes switch
    {
        >= 1024 * 1024 => $"{(bytes / (1024d * 1024)).ToString(bytes >= 100 * 1024 * 1024 ? "N0" : "N2", CultureInfo.InvariantCulture)} MB",
        >= 1024 => $"{(bytes / 1024d).ToString(bytes >= 100 * 1024 ? "N0" : "N2", CultureInfo.InvariantCulture)} KB",
        _ => $"{bytes.ToString(CultureInfo.InvariantCulture)} B"
    };
}
