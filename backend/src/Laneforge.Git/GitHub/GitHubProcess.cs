namespace Laneforge.Git.GitHub;

[SingletonService]
internal sealed partial class GitHubProcess(IProcessRunner runner, GitEnvironment environment, IOptions<GitOptions> options, ILogger<GitHubProcess> logger)
{
    public async Task<GitOutput> RunAsync(
        GhCommand command,
        string executable,
        string workingDirectory,
        IReadOnlyList<string> arguments,
        ReadOnlyMemory<byte> input,
        CancellationToken cancellationToken)
    {
        var started = Stopwatch.GetTimestamp();
        ProcessResult result;
        try
        {
            result = await runner.RunAsync(
                new ProcessRequest(executable, arguments)
                {
                    WorkingDirectory = workingDirectory,
                    Environment = environment.GitHubVariables,
                    Input = input,
                    RawOutput = true,
                    Timeout = command is GhCommand.Version or GhCommand.AuthStatus ? options.Value.ProbeTimeout : options.Value.NetworkTimeout
                },
                cancellationToken);
        }
        catch (ProcessStartException)
        {
            throw GitHubErrors.CliMissing();
        }

        GitMetrics.CommandDuration.Record(
            Stopwatch.GetElapsedTime(started).TotalMilliseconds,
            new KeyValuePair<string, object?>("command", GitHubCommandNames.Of(command)),
            new KeyValuePair<string, object?>("outcome", result.Succeeded ? "ok" : "failed"));
        LogCompleted(command, result.ExitCode);
        return new GitOutput(result);
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "gh {Command} exited with {ExitCode}")]
    private partial void LogCompleted(GhCommand command, int exitCode);
}
