using System.Globalization;
using System.Text.RegularExpressions;
using Laneforge.BenchmarkReport.Abstraction.Running;
using Laneforge.BenchmarkReport.Reports;

namespace Laneforge.BenchmarkReport.Running;

[SingletonService]
internal sealed partial class IdleCheck(ICommandRunner runner)
{
    public const double MaxLoad = 0.20;

    private static readonly TimeSpan Window = TimeSpan.FromSeconds(2);

    public async Task EnsureIdleAsync(string side, CancellationToken cancellationToken)
    {
        var load = await SampleAsync(cancellationToken);
        if (load > MaxLoad)
        {
            throw new MachineBusyException(load, MaxLoad, side);
        }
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

    private async Task<double> SampleAsync(CancellationToken cancellationToken)
    {
        var seconds = Math.Max(1, (int)Window.TotalSeconds).ToString(CultureInfo.InvariantCulture);
        if (OperatingSystem.IsMacOS())
        {
            var output = await runner.CaptureAsync("top", ["-l", "2", "-n", "0", "-s", seconds], ".", cancellationToken);
            return ParseTop(output);
        }

        if (OperatingSystem.IsWindows())
        {
            var output = await runner.CaptureAsync(
                "powershell",
                ["-NoProfile", "-Command", $"(Get-Counter '\\Processor(_Total)\\% Processor Time' -SampleInterval 1 -MaxSamples {seconds}).CounterSamples | Measure-Object -Property CookedValue -Average | ForEach-Object {{ $_.Average }}"],
                ".",
                cancellationToken);
            return double.Parse(output.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture) / 100;
        }

        throw new ReportException("the CPU idle check supports macOS and Windows; pass --skip-idle-check");
    }

    [GeneratedRegex(@"CPU usage:.*?(?<idle>[0-9.]+)% idle")]
    private static partial Regex IdleLine();
}
