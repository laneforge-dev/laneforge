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

namespace Laneforge.Testing.Git;

public sealed class FakeGitTransaction(FakeGit git, IGitJournal journal) : IGitTransaction
{
    public GitOperationId Operation => journal.Operation;

    public IGitRepository In(string path) => new FakeGitRepository(git, path, journal);

    public Task<GitInitResult> InitAsync(string path, string initialCommitMessage, CancellationToken cancellationToken)
    {
        lock (git.State)
        {
            if (git.State.BaseBranches.ContainsKey(path))
            {
                throw new RepositoryAlreadyGitException(path);
            }
        }

        return git.RunAsync(path, GitCommand.Init, FakeGitRule.Supported, journal, () =>
        {
            git.WithRepository(path);
            return new GitInitResult(path, "main", git.State.Branches[path]["main"]);
        }, cancellationToken);
    }
}
