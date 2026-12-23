using Laneforge.Common.Errors;
using Laneforge.Git.Abstraction;
using Laneforge.Git.Abstraction.Repositories;
using Laneforge.Git.Abstraction.Transactions;
using Laneforge.Git.Exceptions;
using Laneforge.Git.Models.Changes;
using Laneforge.Git.Models.Commands;
using Laneforge.Git.Models.History;
using Laneforge.Git.Models.Installation;
using Laneforge.Git.Models.Repositories;
using Laneforge.Git.Models.Status;
using Laneforge.Git.Models.Transactions;
using Laneforge.Testing.Texts;

namespace Laneforge.Testing.Git;

public sealed class FakeGit : IGit
{
    private readonly List<GitJournalEntry> _undone = [];
    private readonly List<GitJournalEntry> _finalized = [];
    private readonly Dictionary<GitCommand, Task> _holds = [];
    private readonly Dictionary<GitCommand, LaneforgeException> _lastingFailures = [];
    private Exception? _finalizeFailure;

    public FakeGitState State { get; } = new();
    public IReadOnlyList<GitJournalEntry> Undone => _undone;
    public IReadOnlyList<GitJournalEntry> Finalized => _finalized;

    public FakeGit WithRepository(string path, string baseBranch = "main")
    {
        lock (State)
        {
            var head = FakeGitState.NewSha();
            State.BaseBranches[path] = baseBranch;
            State.CurrentBranches[path] = baseBranch;
            State.Branches[path] = new Dictionary<string, string>(StringComparer.Ordinal) { [baseBranch] = head };
            State.Worktrees[path] = [new GitWorktree(path, head, baseBranch, true, false, false, false, null)];
            State.Stashes[path] = [];
        }

        return this;
    }

    public FakeGit FailNext(GitCommand command, LaneforgeException exception)
    {
        lock (State)
        {
            State.Failures[command] = exception;
        }

        return this;
    }

    public FakeGit FailAlways(GitCommand command, LaneforgeException exception)
    {
        lock (State)
        {
            _lastingFailures[command] = exception;
        }

        return this;
    }

    public FakeGit FailFinalize(Exception? exception)
    {
        lock (State)
        {
            _finalizeFailure = exception;
        }

        return this;
    }

    public FakeGit HoldNext(GitCommand command, Task release)
    {
        lock (State)
        {
            _holds[command] = release;
        }

        return this;
    }

    public Task<GitInstallation> InspectAsync(CancellationToken cancellationToken) =>
        Task.FromResult(new GitInstallation(GitReadiness.Ready, "git", new Version(2, 45), new Version(2, 38), TestText.Of("Git 2.45 is ready.")));

    public Task<GitRepositoryLocation> LocateAsync(string path, string? baseBranch, CancellationToken cancellationToken)
    {
        lock (State)
        {
            if (!State.BaseBranches.TryGetValue(path, out var defaultBranch))
            {
                throw new NotAGitRepositoryException(path);
            }

            var branch = baseBranch ?? defaultBranch;
            if (!State.Branches[path].ContainsKey(branch))
            {
                throw new BaseBranchNotFoundException(baseBranch);
            }

            return Task.FromResult(new GitRepositoryLocation(path, branch));
        }
    }

    public IGitRepository In(string path) => new FakeGitRepository(this, path, null);

    public IGitTransaction BeginTransaction(IGitJournal journal) => new FakeGitTransaction(this, journal);

    public Task UndoAsync(GitJournalEntry entry, CancellationToken cancellationToken)
    {
        lock (State)
        {
            _undone.Add(entry);
        }

        return Task.CompletedTask;
    }

    public Task FinalizeAsync(GitJournalEntry entry, CancellationToken cancellationToken)
    {
        lock (State)
        {
            if (_finalizeFailure is { } failure)
            {
                return Task.FromException(failure);
            }

            _finalized.Add(entry);
            if (entry.Command == GitCommand.WorktreeAdd && State.Worktrees.TryGetValue(entry.Payload, out var worktrees))
            {
                for (var index = 0; index < worktrees.Count; index++)
                {
                    worktrees[index] = worktrees[index] with { IsLocked = false, LockReason = null };
                }
            }
        }

        return Task.CompletedTask;
    }

    internal async Task<T> RunAsync<T>(string path, GitCommand command, FakeGitRule rule, IGitJournal? journal, Func<T> step, CancellationToken cancellationToken)
    {
        Task? hold;
        lock (State)
        {
            State.Record(new FakeGitCall(path, command, journal is not null));
            if (State.Failures.Remove(command, out var failure) || _lastingFailures.TryGetValue(command, out failure))
            {
                throw failure;
            }

            _holds.Remove(command, out hold);
        }

        if (hold is not null)
        {
            await hold.WaitAsync(cancellationToken);
        }

        if (journal is null || rule == FakeGitRule.NotNeeded)
        {
            return Step(step);
        }

        if (rule == FakeGitRule.NotPossible)
        {
            throw new GitCommandNotTransactionalException(command);
        }

        await journal.RecordAsync(new GitJournalEntry(command, GitJournalPhase.Undo, path), cancellationToken);
        var result = Step(step);
        if (rule == FakeGitRule.SupportedWithFinalize)
        {
            await journal.RecordAsync(new GitJournalEntry(command, GitJournalPhase.Finalize, path), cancellationToken);
        }

        return result;
    }

    private T Step<T>(Func<T> step)
    {
        lock (State)
        {
            return step();
        }
    }
}
