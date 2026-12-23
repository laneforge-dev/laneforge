namespace Laneforge.App.Abstraction.Workspaces;

internal interface IPullRequestBodyAdditions
{
    Task<string> CompleteAsync(Guid laneId, string body, CancellationToken cancellationToken);
}
