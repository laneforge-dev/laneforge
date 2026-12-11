using Laneforge.Contracts.Features.SessionImports.Endpoints.ScanSessions;
using Laneforge.Contracts.Features.SessionImports.Models;
using Laneforge.Core.Agents.Observed.Options;
using Laneforge.Host.Features.Agents.Extensions;
using Laneforge.Host.Features.Agents.Services;
using Laneforge.Host.Features.SessionImports.Extensions;

namespace Laneforge.Host.Features.SessionImports.Endpoints.ScanSessions;

internal sealed class ScanSessionsQueryHandler(
    ObservedLogCatalog catalog,
    ILaneforgeDatabase database,
    AgentRepositoryResolver repositoryResolver,
    IOptions<ObservedSessionsOptions> options,
    TimeProvider timeProvider) : IQueryHandler<ScanSessionsQuery, ScanSessionsResponse>
{
    private const int ExcerptLength = 400;

    public async ValueTask<ScanSessionsResponse> Handle(ScanSessionsQuery query, CancellationToken cancellationToken)
    {
        var deleted = await database.DeletedSessions.ListKeysAsync(cancellationToken);
        var heads = (await catalog.FindAsync(timeProvider.GetUtcNow() - options.Value.ImportMaxAge, cancellationToken))
            .Where(head => !string.IsNullOrWhiteSpace(head.Cwd))
            .Where(head => !deleted.Contains((head.Vendor, head.ExternalSessionId)))
            .GroupBy(head => (head.Vendor, head.ExternalSessionId))
            .Select(group => group.MaxBy(head => head.LastActivityAt)!)
            .ToArray();
        var sessions = (await database.AgentSessions.NewestFirst().ToListAsync(cancellationToken))
            .Where(session => session.ExternalSessionId is not null)
            .GroupBy(session => (session.Vendor, session.ExternalSessionId!))
            .ToDictionary(group => group.Key, group => group.First());

        List<SessionImportFolderContract> folders = [];
        foreach (var folder in heads.GroupBy(head => head.Cwd!, StringComparer.Ordinal))
        {
            var classified = await repositoryResolver.ClassifyAsync(folder.Key, cancellationToken);
            folders.Add(new SessionImportFolderContract(
                folder.Key,
                classified.State.ToContract(),
                classified.RepositoryId,
                classified.MainWorktreePath,
                [
                    .. folder
                        .OrderByDescending(head => head.LastActivityAt)
                        .Select(head =>
                        {
                            var stored = sessions.GetValueOrDefault((head.Vendor, head.ExternalSessionId));
                            return new SessionImportCandidateContract(
                                head.Vendor.ToContract(),
                                head.ExternalSessionId,
                                stored?.Title ?? head.Title,
                                head.LastActivityAt,
                                stored is { Kind: AgentSessionKind.Managed } or { RepositoryId: not null },
                                stored?.Id,
                                head.Branch,
                                Excerpt(head.FirstPrompt));
                        })
                ]));
        }

        return new ScanSessionsResponse(
        [
            .. folders.OrderByDescending(folder => folder.Sessions.Max(session => session.LastActivityAt))
        ]);
    }

    private static string? Excerpt(string? prompt) =>
        prompt is { Length: > ExcerptLength } ? $"{prompt[..ExcerptLength]}…" : prompt;
}
