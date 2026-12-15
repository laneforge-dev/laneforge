namespace Laneforge.Benchmarks.Baseline;

internal static class BenchmarkFixtures
{
    public const string Variable = "LANEFORGE_BENCH_FIXTURES";

    public static string Root
    {
        get
        {
            var configured = Environment.GetEnvironmentVariable(Variable);
            return !string.IsNullOrEmpty(configured)
                ? configured
                : throw new InvalidOperationException($"Set {Variable}; scripts/benchmark.sh sets it to backend/benchmarks/fixtures of the refactor branch.");
        }
    }

    public static string PathOf(string relativePath)
    {
        var path = Path.Combine(Root, relativePath);
        return File.Exists(path) ? path : throw new FileNotFoundException($"Fixture {relativePath} is missing.", path);
    }

    public static byte[] Bytes(string relativePath) => File.ReadAllBytes(PathOf(relativePath));

    public static string Text(string relativePath) => File.ReadAllText(PathOf(relativePath));

    public static byte[][] Lines(string relativePath)
    {
        var data = Bytes(relativePath);
        List<byte[]> lines = [];
        var start = 0;
        for (var index = 0; index < data.Length; index++)
        {
            if (data[index] == (byte)'\n')
            {
                lines.Add(data[start..index]);
                start = index + 1;
            }
        }

        if (start < data.Length)
        {
            lines.Add(data[start..]);
        }

        return [.. lines];
    }
}
