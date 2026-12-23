namespace Laneforge.Cli.IntegrationTests.Support;

internal static class CliExecutable
{
    public static string Assembly { get; } = Find();

    private static string Find()
    {
        var output = new DirectoryInfo(AppContext.BaseDirectory);
        for (var directory = output; directory is not null; directory = directory.Parent)
        {
            var candidate = Path.Combine(directory.FullName, "src", "Laneforge.Cli", "bin", output.Parent!.Name, output.Name, "laneforge-cli.dll");
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new InvalidOperationException("The Laneforge CLI is not built.");
    }
}
