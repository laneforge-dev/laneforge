using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Persistence;
using Laneforge.App.Tasks.Exceptions;
using Laneforge.App.Tasks.Models;
using Laneforge.App.Workspaces.Repositories.Models;
using Laneforge.App.Workspaces.Repositories.Persistence;
using Laneforge.Git.Abstraction.GitHub;
using Laneforge.Git.Exceptions;
using Laneforge.Git.Models.GitHub;

namespace Laneforge.App.Tasks.Issues;

[ScopedService]
internal sealed class TaskIssueSource(ILaneforgeStore store, IGitHub gitHub)
{
    public Task<RepositoryRecord> RepositoryAsync(Guid repositoryId, CancellationToken cancellationToken) =>
        store.Repositories.GetAsync(repositoryId, cancellationToken);

    public Task<IReadOnlyList<RepositoryRecord>> RepositoriesAsync(CancellationToken cancellationToken) =>
        store.Repositories.Where(repository => repository.DeletedAt == null).ToListAsync(cancellationToken);

    public async Task<bool> HasGitHubRemoteAsync(RepositoryRecord repository, CancellationToken cancellationToken)
    {
        var access = await gitHub.In(repository.Path).Auth.StatusAsync(cancellationToken);
        return access.Availability != GitHubAvailability.NoGitHubRemote;
    }

    public Task<IReadOnlyList<GitHubIssue>> ListOpenAsync(RepositoryRecord repository, CancellationToken cancellationToken) =>
        CallAsync(repository, issues => issues.ListOpenAsync(cancellationToken), cancellationToken);

    public async Task<GitHubIssue> GetAsync(RepositoryRecord repository, int number, CancellationToken cancellationToken) =>
        await CallAsync(repository, issues => issues.GetAsync(number, cancellationToken), cancellationToken) ?? throw new TaskIssueNotFoundException(number);

    public async Task<Dictionary<string, TaskItemRecord>> ImportedAsync(Guid repositoryId, CancellationToken cancellationToken)
    {
        var rows = await store.Tasks.Where(task => task.RepositoryId == repositoryId && task.IssueNodeId != null).ToListAsync(cancellationToken);
        var result = new Dictionary<string, TaskItemRecord>(rows.Count, StringComparer.Ordinal);
        foreach (var row in rows)
        {
            result[row.IssueNodeId!] = row;
        }

        return result;
    }

    private async Task<T> CallAsync<T>(RepositoryRecord repository, Func<IGitHubIssues, Task<T>> call, CancellationToken cancellationToken)
    {
        var github = gitHub.In(repository.Path);
        var access = await github.Auth.StatusAsync(cancellationToken);
        if (!access.IsAvailable)
        {
            throw new TaskIssuesUnavailableException(access.Availability);
        }

        try
        {
            return await call(github.Issues);
        }
        catch (GitHubUnavailableException exception)
        {
            throw new TaskIssuesUnavailableException(exception.Access.Availability);
        }
    }
}
