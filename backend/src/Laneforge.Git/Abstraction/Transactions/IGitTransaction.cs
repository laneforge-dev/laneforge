namespace Laneforge.Git.Abstraction.Transactions;

public interface IGitTransaction
{
    GitOperationId Operation { get; }
    IGitRepository In(string path);
    Task<GitInitResult> InitAsync(string path, string initialCommitMessage, CancellationToken cancellationToken);
}
