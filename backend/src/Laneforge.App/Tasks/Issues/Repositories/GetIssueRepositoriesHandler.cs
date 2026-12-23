using Mediator;

namespace Laneforge.App.Tasks.Issues.Repositories;

internal sealed class GetIssueRepositoriesHandler(TaskIssueSource issues) : IQueryHandler<GetIssueRepositoriesQuery, IReadOnlyList<Guid>>
{
    public async ValueTask<IReadOnlyList<Guid>> Handle(GetIssueRepositoriesQuery query, CancellationToken cancellationToken)
    {
        var repositories = await issues.RepositoriesAsync(cancellationToken);
        var result = new List<Guid>(repositories.Count);
        foreach (var repository in repositories)
        {
            if (await issues.HasGitHubRemoteAsync(repository, cancellationToken))
            {
                result.Add(repository.Id);
            }
        }

        return result;
    }
}
