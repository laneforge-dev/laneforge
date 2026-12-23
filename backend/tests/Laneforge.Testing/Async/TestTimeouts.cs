namespace Laneforge.Testing.Async;

public static class TestTimeouts
{
    private static readonly double Multiplier =
        string.Equals(System.Environment.GetEnvironmentVariable("CI"), "true", StringComparison.OrdinalIgnoreCase) ? 2 : 1;

    public static TimeSpan Short { get; } = TimeSpan.FromSeconds(2 * Multiplier);

    public static TimeSpan Default { get; } = TimeSpan.FromSeconds(10 * Multiplier);

    public static TimeSpan Long { get; } = TimeSpan.FromSeconds(30 * Multiplier);
}
