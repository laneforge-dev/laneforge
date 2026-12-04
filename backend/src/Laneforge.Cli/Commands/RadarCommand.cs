namespace Laneforge.Cli.Commands;

[RegisterCommands]
internal sealed class RadarCommand(RepositoryLocator locator, ConflictRadarAnalyzer analyzer)
{
    /// <summary>Analyze conflicting lanes in a repository</summary>
    /// <param name="repo">Repository path</param>
    /// <param name="base">Base branch</param>
    /// <param name="json">Print JSON</param>
    /// <param name="cancellationToken">Cancels the analysis</param>
    [Command("radar")]
    public async Task<int> RunAsync(
        [HideDefaultValue] string? repo = null,
        [HideDefaultValue] string? @base = null,
        bool json = false,
        CancellationToken cancellationToken = default)
    {
        var output = Console.Out;
        var error = Console.Error;
        var path = Path.GetFullPath(repo ?? Environment.CurrentDirectory);
        if (!Directory.Exists(path))
        {
            await error.WriteLineAsync($"The folder '{path}' does not exist.");
            return 1;
        }

        var mainWorktree = await locator.FindMainWorktreeAsync(path, cancellationToken);
        if (mainWorktree is null || mainWorktree.IsBare)
        {
            await error.WriteLineAsync($"The folder '{path}' is not inside a supported git repository.");
            return 1;
        }

        var baseBranch = await locator.ResolveBaseBranchAsync(mainWorktree.Path, @base, cancellationToken);
        if (baseBranch is null)
        {
            await error.WriteLineAsync(string.IsNullOrWhiteSpace(@base)
                ? "Neither 'main' nor 'master' exists. Pass the base branch with --base."
                : $"The base branch '{@base}' does not exist.");
            return 1;
        }

        var snapshot = await analyzer.AnalyzeAsync(
            new RadarRepository(Guid.Empty, mainWorktree.Path, baseBranch),
            cancellationToken);
        var result = RadarOutput.From(snapshot);
        if (json)
        {
            await output.WriteLineAsync(JsonSerializer.Serialize(result, CliJsonContext.Default.RadarOutput));
        }
        else
        {
            WriteTable(result, output);
        }

        if (result.Error is not null)
        {
            if (!json)
            {
                await error.WriteLineAsync(result.Error);
            }
            return 1;
        }

        return result.Overlaps.Count == 0 ? 0 : 2;
    }

    private static void WriteTable(RadarOutput result, TextWriter output)
    {
        output.WriteLine($"Base: {result.BaseBranch} ({Short(result.BaseCommit)})");
        output.WriteLine("LANE\tKIND\tAHEAD\tBEHIND\tFILES\tDIRTY");
        foreach (var lane in result.Lanes)
        {
            output.WriteLine($"{lane.Name}\t{lane.Kind}\t{lane.AheadBy}\t{lane.BehindBy}\t{lane.FileCount}\t{(lane.Dirty ? "yes" : "no")}");
        }

        if (result.Overlaps.Count == 0)
        {
            output.WriteLine("No overlaps.");
            return;
        }

        output.WriteLine("OVERLAPS");
        foreach (var overlap in result.Overlaps)
        {
            output.WriteLine($"{overlap.Path}\t{string.Join(", ", overlap.Lanes)}");
        }
    }

    private static string Short(string value) => value.Length <= 8 ? value : value[..8];
}
