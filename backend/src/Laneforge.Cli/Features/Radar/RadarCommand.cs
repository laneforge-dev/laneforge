namespace Laneforge.Cli.Features.Radar;

[RegisterCommands]
internal sealed class RadarCommand(RepositoryLocator locator, ConflictRadarAnalyzer analyzer, TerminalWriter writer)
{
    private const int OverlapsExitCode = 2;

    /// <summary>Analyze conflicting lanes in a repository</summary>
    /// <param name="repo">Repository path</param>
    /// <param name="base">Base branch</param>
    /// <param name="cancellationToken">Cancels the analysis</param>
    [Command("radar")]
    public async Task<int> RunAsync(
        [HideDefaultValue] string? repo = null,
        [HideDefaultValue] string? @base = null,
        CancellationToken cancellationToken = default)
    {
        var located = await locator.LocateAsync(Path.GetFullPath(repo ?? Environment.CurrentDirectory), @base, cancellationToken);
        var snapshot = await analyzer.AnalyzeAsync(
            new RadarRepository(Guid.Empty, located.MainWorktreePath, located.BaseBranch),
            cancellationToken);
        var result = RadarOutput.From(snapshot);
        await writer.WriteAsync(result, cancellationToken);
        if (result.Error is not null)
        {
            return await writer.FailAsync(result.Error, cancellationToken);
        }

        return result.Overlaps.Count == 0 ? 0 : OverlapsExitCode;
    }
}
