namespace Laneforge.Host.Features.LaneGit.Models;

internal sealed record PullRequestProcessResult(bool Started, int ExitCode, string StandardOutput, string StandardError);
