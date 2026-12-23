namespace Laneforge.Git.Repositories;

internal readonly record struct GitContext(GitServices Services, string Path, GitTransaction? Transaction, bool Covered)
{
    public GitContext CoveredByParent() => this with { Covered = true };

    public GitContext At(string path) => this with { Path = path };

    public ValueTask<KeyedLockLease> LockAsync(CancellationToken cancellationToken) =>
        Services.Locks.AcquireAsync(Path, cancellationToken);

    public Task<GitOutput> ReadAsync(GitCommand command, IReadOnlyList<string> arguments, CancellationToken cancellationToken) =>
        RunAsync(GitInvocation.Of(command, Path, arguments), null, null, cancellationToken);

    public Task<GitOutput> ReadAsync(GitCommand command, IReadOnlyList<string> arguments, GitExitCodes accepted, CancellationToken cancellationToken) =>
        RunAsync(GitInvocation.Of(command, Path, arguments).Accepting(accepted), null, null, cancellationToken);

    public Task<TResult> ReadAsync<TParser, TResult>(GitCommand command, IReadOnlyList<string> arguments, CancellationToken cancellationToken)
        where TParser : class, IGitParser<TResult> =>
        ParseAsync<TParser, TResult>(GitInvocation.Of(command, Path, arguments), cancellationToken);

    public Task<TResult> ReadAsync<TParser, TResult>(GitCommand command, IReadOnlyList<string> arguments, GitExitCodes accepted, CancellationToken cancellationToken)
        where TParser : class, IGitParser<TResult> =>
        ParseAsync<TParser, TResult>(GitInvocation.Of(command, Path, arguments).Accepting(accepted), cancellationToken);

    public async Task<TResult> ParseAsync<TParser, TResult>(GitInvocation invocation, CancellationToken cancellationToken)
        where TParser : class, IGitParser<TResult>
    {
        using var output = await RunAsync(invocation, null, null, cancellationToken);
        return Parse<TParser, TResult>(invocation.Command, output);
    }

    public TResult Parse<TParser, TResult>(GitCommand command, GitOutput output)
        where TParser : class, IGitParser<TResult> =>
        GitParsing.Parse(Services.Parsers.Get<TParser>(), command, output.Span, output.ExitCode);

    public async Task ExecuteAsync(GitInvocation invocation, GitJournalPayload? undo, GitJournalPayload? finalize, CancellationToken cancellationToken)
    {
        using (await RunAsync(invocation, undo, finalize, cancellationToken))
        {
        }
    }

    public Task ExecuteAsync(GitCommand command, IReadOnlyList<string> arguments, CancellationToken cancellationToken) =>
        ExecuteAsync(GitInvocation.Of(command, Path, arguments), null, null, cancellationToken);

    public async Task<GitOutput> RunAsync(
        GitInvocation invocation,
        GitJournalPayload? undo,
        GitJournalPayload? finalize,
        CancellationToken cancellationToken)
    {
        var journaled = await RecordUndoAsync(invocation.Command, undo, cancellationToken);
        var delays = Services.Options.LockRetryDelays;
        for (var attempt = 0; ; attempt++)
        {
            var started = Stopwatch.GetTimestamp();
            var output = await Services.Process.RunAsync(invocation, cancellationToken);
            if (output.IsAccepted(invocation.Accepted))
            {
                Record(invocation.Command, started, "ok");
                if (journaled && GitCommandInfo.Finalize(invocation.Command) == GitFinalize.Required)
                {
                    try
                    {
                        await Transaction!.RecordAsync(invocation.Command, GitJournalPhase.Finalize, Required(invocation.Command, finalize), cancellationToken);
                    }
                    catch
                    {
                        output.Dispose();
                        throw;
                    }
                }

                return output;
            }

            using (output)
            {
                var kind = GitErrors.KindOf(invocation.Command, output.StandardError);
                if (kind == GitErrorKind.LockContention && !output.TimedOut && attempt < delays.Length)
                {
                    Record(invocation.Command, started, "locked");
                    GitMetrics.LockRetries.Add(1, new KeyValuePair<string, object?>("command", invocation.Command.ToText()));
                    await Task.Delay(delays[attempt], Services.Time, cancellationToken);
                    continue;
                }

                Record(invocation.Command, started, "failed");
                throw GitErrors.Classify(invocation, kind, output.ExitCode, output.StandardError, output.TimedOut);
            }
        }
    }

    private async ValueTask<bool> RecordUndoAsync(GitCommand command, GitJournalPayload? undo, CancellationToken cancellationToken)
    {
        if (Transaction is not { } transaction)
        {
            return false;
        }

        switch (GitCommandInfo.Undo(command))
        {
            case GitUndo.NotPossible:
                throw new GitCommandNotTransactionalException(command);
            case GitUndo.Supported when !Covered:
                await transaction.RecordAsync(command, GitJournalPhase.Undo, Required(command, undo), cancellationToken);
                return true;
            default:
                return false;
        }
    }

    private static GitJournalPayload Required(GitCommand command, GitJournalPayload? payload) =>
        payload ?? throw new InvalidOperationException($"Git command '{command}' needs journal data inside a transaction.");

    private static void Record(GitCommand command, long started, string outcome) =>
        GitMetrics.CommandDuration.Record(
            Stopwatch.GetElapsedTime(started).TotalMilliseconds,
            new KeyValuePair<string, object?>("command", command.ToText()),
            new KeyValuePair<string, object?>("outcome", outcome));
}
