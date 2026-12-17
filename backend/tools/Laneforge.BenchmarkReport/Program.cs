using System.Globalization;
using Laneforge.BenchmarkReport.Commands;
using Laneforge.BenchmarkReport.Fixtures;
using Laneforge.BenchmarkReport.Paths;
using Laneforge.BenchmarkReport.Reports;

try
{
    var paths = RepositoryPaths.Find(Directory.GetCurrentDirectory());
    return args switch
    {
        ["fixtures"] => FixturesCommand.Run(paths, FixtureGenerator.DefaultSeed),
        ["fixtures", "--seed", var seed] => FixturesCommand.Run(paths, int.Parse(seed, CultureInfo.InvariantCulture)),
        ["run", var className, .. var options] => await RunCommand.RunAsync(
            paths,
            className,
            OptionValue(options, "--baseline-ref") ?? RunCommand.DefaultBaselineReference,
            options.Contains("--skip-idle-check", StringComparer.Ordinal),
            CancellationToken.None),
        ["report", var className] => ReportCommand.Run(paths, className),
        ["script-report", var measurement, var side, var output] => ScriptReportCommand.Run(paths, measurement, side, output),
        _ => Usage()
    };
}
catch (ReportException exception)
{
    Console.Error.WriteLine(exception.Message);
    return 1;
}

static string? OptionValue(string[] options, string name)
{
    var index = Array.IndexOf(options, name);
    return index >= 0 && index + 1 < options.Length ? options[index + 1] : null;
}

static int Usage()
{
    Console.Error.WriteLine("Usage: benchmark fixtures [--seed <n>] | run <Class> [--baseline-ref bench/baseline] [--skip-idle-check] | report <Class> | script-report <measurement file> before|after <result file>");
    return 64;
}
