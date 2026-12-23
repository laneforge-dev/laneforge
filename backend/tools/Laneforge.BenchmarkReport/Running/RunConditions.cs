using System.Globalization;
using Laneforge.BenchmarkReport.Fixtures;

namespace Laneforge.BenchmarkReport.Running;

internal sealed record RunConditions(int Seed, bool IdleCheckPassed)
{
    public static RunConditions Read(string path)
    {
        if (!File.Exists(path))
        {
            return new RunConditions(FixtureGenerator.DefaultSeed, false);
        }

        var parts = File.ReadAllText(path).Trim().Split('\t');
        return new RunConditions(int.Parse(parts[0], CultureInfo.InvariantCulture), parts.Length > 1 && bool.Parse(parts[1]));
    }

    public void Write(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, string.Create(CultureInfo.InvariantCulture, $"{Seed}\t{IdleCheckPassed}\n"));
    }
}
