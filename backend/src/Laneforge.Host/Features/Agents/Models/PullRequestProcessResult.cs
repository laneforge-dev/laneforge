namespace Laneforge.Host.Features.Agents.Models;

internal sealed record PullRequestProcessResult(bool Started, int ExitCode, string StandardOutput, string StandardError);
