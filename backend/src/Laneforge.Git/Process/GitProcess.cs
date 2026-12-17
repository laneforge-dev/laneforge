using System.Runtime.CompilerServices;

namespace Laneforge.Git.Process;

[SingletonService]
internal sealed partial class GitProcess(
    IProcessRunner runner,
    GitExecutable executable,
    GitEnvironment environment,
    IGitPlatform platform,
    IOptions<GitOptions> options,
    ILogger<GitProcess> logger)
{
    public async Task<GitOutput> RunAsync(GitInvocation invocation, CancellationToken cancellationToken)
    {
        var request = await RequestAsync(invocation, cancellationToken);
        var result = await runner.RunAsync(request, cancellationToken);
        LogCompleted(invocation.Command, result.ExitCode);
        return new GitOutput(result);
    }

    public async IAsyncEnumerable<IPooledBuffer<byte>> ReadLinesAsync(
        GitInvocation invocation,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var request = await RequestAsync(invocation, cancellationToken);
        var started = Stopwatch.GetTimestamp();
        using var timeout = new CancellationTokenSource(request.Timeout!.Value);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeout.Token);
        await using var process = runner.Start(request);
        if (invocation.Input.IsEmpty)
        {
            process.CloseInput();
        }

        await foreach (var line in process.ReadLinesAsync(linked.Token))
        {
            yield return line;
        }

        var exitCode = await process.WaitForExitAsync(linked.Token);
        LogCompleted(invocation.Command, exitCode);
        var accepted = GitErrors.IsAccepted(invocation.Accepted, exitCode);
        GitMetrics.CommandDuration.Record(
            Stopwatch.GetElapsedTime(started).TotalMilliseconds,
            new KeyValuePair<string, object?>("command", invocation.Command.ToText()),
            new KeyValuePair<string, object?>("outcome", accepted ? "ok" : "failed"));
        if (!accepted)
        {
            var standardError = process.StandardErrorTail;
            throw GitErrors.Classify(invocation, GitErrors.KindOf(invocation.Command, standardError), exitCode, standardError, false);
        }
    }

    private async ValueTask<ProcessRequest> RequestAsync(GitInvocation invocation, CancellationToken cancellationToken)
    {
        if (!Directory.Exists(invocation.WorkingDirectory))
        {
            throw new RepositoryFolderNotFoundException(invocation.WorkingDirectory);
        }

        return new ProcessRequest(await executable.PathAsync(cancellationToken), [.. platform.GlobalArguments, .. invocation.Arguments])
        {
            WorkingDirectory = invocation.WorkingDirectory,
            Environment = environment.Variables,
            Input = invocation.Input,
            RawOutput = true,
            MaxOutputBytes = invocation.OutputLimit,
            Timeout = invocation.UsesNetwork ? options.Value.NetworkTimeout : options.Value.CommandTimeout
        };
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "git {Command} exited with {ExitCode}")]
    private partial void LogCompleted(GitCommand command, int exitCode);
}
