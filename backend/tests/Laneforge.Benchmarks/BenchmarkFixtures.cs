namespace Laneforge.Benchmarks;

internal static class BenchmarkFixtures
{
    public const string Variable = "LANEFORGE_BENCH_FIXTURES";

    public static string Root
    {
        get
        {
            var configured = Environment.GetEnvironmentVariable(Variable);
            if (!string.IsNullOrEmpty(configured))
            {
                return configured;
            }

            for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
            {
                var candidate = Path.Combine(directory.FullName, "backend", "benchmarks", "fixtures");
                if (Directory.Exists(candidate))
                {
                    return candidate;
                }
            }

            throw new InvalidOperationException($"Set {Variable} or run `scripts/benchmark.sh fixtures` first.");
        }
    }

    public static string PathOf(string relativePath)
    {
        var path = Path.Combine(Root, relativePath);
        return File.Exists(path) ? path : throw new FileNotFoundException($"Fixture {relativePath} is missing; run `scripts/benchmark.sh fixtures`.", path);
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
