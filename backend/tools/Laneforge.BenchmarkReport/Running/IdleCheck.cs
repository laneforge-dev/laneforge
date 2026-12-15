using System.Globalization;
using System.Text.RegularExpressions;
using Laneforge.BenchmarkReport.Reports;

namespace Laneforge.BenchmarkReport.Running;

internal static partial class IdleCheck
{
    public const double MaxLoad = 0.20;
    public const int ExitCode = 3;

    public static async Task<double> SampleAsync(TimeSpan window, CancellationToken cancellationToken)
    {
        if (OperatingSystem.IsMacOS())
        {
            var seconds = Math.Max(1, (int)window.TotalSeconds).ToString(CultureInfo.InvariantCulture);
            var output = await CommandRunner.CaptureAsync("top", ["-l", "2", "-n", "0", "-s", seconds], ".", cancellationToken);
            return ParseTop(output);
        }

        if (OperatingSystem.IsWindows())
        {
            var samples = Math.Max(1, (int)window.TotalSeconds).ToString(CultureInfo.InvariantCulture);
            var output = await CommandRunner.CaptureAsync(
                "powershell",
                ["-NoProfile", "-Command", $"(Get-Counter '\\Processor(_Total)\\% Processor Time' -SampleInterval 1 -MaxSamples {samples}).CounterSamples | Measure-Object -Property CookedValue -Average | ForEach-Object {{ $_.Average }}"],
                ".",
                cancellationToken);
            return double.Parse(output.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture) / 100;
        }

        throw new ReportException("the CPU idle check supports macOS and Windows; pass --skip-idle-check");
    }

    public static double ParseTop(string output)
    {
        var matches = IdleLine().Matches(output);
        if (matches.Count == 0)
        {
            throw new ReportException("top printed no CPU usage line");
        }

        var idle = double.Parse(matches[^1].Groups["idle"].Value, NumberStyles.Float, CultureInfo.InvariantCulture);
        return Math.Clamp(1 - idle / 100, 0, 1);
    }

    [GeneratedRegex(@"CPU usage:.*?(?<idle>[0-9.]+)% idle")]
    private static partial Regex IdleLine();
}
