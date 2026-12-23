using Laneforge.Git.Abstraction;

namespace Laneforge.Cli.Commands.Radar;

[RegisterCommands]
internal sealed class RadarCommand(IGit git, RadarAnalysis analysis, TerminalWriter writer)
{
    public const int OverlapsExitCode = 2;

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
        var location = await git.LocateAsync(Path.GetFullPath(repo ?? Environment.CurrentDirectory), @base, cancellationToken);
        var result = await analysis.RunAsync(location, cancellationToken);
        await writer.WriteAsync(result, cancellationToken);
        if (result.Error is not null)
        {
            await writer.ErrorAsync(result.Error, cancellationToken);
            return CommandExitCodes.Failed;
        }

        return result.Overlaps.Count == 0 ? CommandExitCodes.Success : OverlapsExitCode;
    }
}
