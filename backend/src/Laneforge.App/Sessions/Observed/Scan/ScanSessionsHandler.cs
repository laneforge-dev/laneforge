using Laneforge.Agents.Abstraction;
using Laneforge.Agents.Models.Observed;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Persistence;
using Laneforge.App.Sessions.Models;
using Laneforge.App.Settings;
using Laneforge.App.Settings.Models;
using Laneforge.Common.Abstraction.Paths;
using Laneforge.Common.Abstraction.Settings;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Contracts.Sessions.Responses;
using Laneforge.Git.Abstraction;
using Mediator;

namespace Laneforge.App.Sessions.Observed.Scan;

internal sealed class ScanSessionsHandler(
    IAgentFactory agents,
    ILaneforgeStore store,
    ObservedLaneResolver lanes,
    IGit git,
    ILaneforgeDirectories directories,
    IPathRules paths,
    ISettings<AgentsSettings> agentSettings,
    IOptions<ObservedOptions> options,
    TimeProvider time) : IQueryHandler<ScanSessionsQuery, ScanSessionsResponse>
{
    private const int ExcerptLength = 400;

    public async ValueTask<ScanSessionsResponse> Handle(ScanSessionsQuery query, CancellationToken cancellationToken)
    {
        var since = time.GetUtcNow() - options.Value.ImportMaxAge;
        var stored = await store.AgentSessions.Where(session => session.ExternalSessionId != null).ToListAsync(cancellationToken);
        var byKey = new Dictionary<string, AgentSessionRecord>(StringComparer.Ordinal);
        foreach (var session in stored)
        {
            byKey.TryAdd(Key(session.AgentId.Value, session.ExternalSessionId!), session);
        }

        var folders = new Dictionary<string, List<SessionImportCandidateContract>>(StringComparer.Ordinal);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var agent in agents.All)
        {
            var heads = await agent.ObservedSessions.ListAsync(since, agentSettings.Current.For(agent.Descriptor.Id), cancellationToken);
            foreach (var head in Newest(heads))
            {
                var key = Key(agent.Descriptor.Id.Value, head.ExternalSessionId);
                if (string.IsNullOrWhiteSpace(head.Cwd) || !seen.Add(key))
                {
                    continue;
                }

                var existing = byKey.GetValueOrDefault(key);
                if (existing is { DeletedAt: not null })
                {
                    if (await store.IsBlockedAsync(existing, cancellationToken))
                    {
                        continue;
                    }

                    existing = null;
                }

                if (!folders.TryGetValue(head.Cwd, out var candidates))
                {
                    candidates = [];
                    folders[head.Cwd] = candidates;
                }

                candidates.Add(new SessionImportCandidateContract(
                    agent.Descriptor.Id.Value,
                    head.ExternalSessionId,
                    existing?.Title ?? head.Title,
                    head.LastActivityAt,
                    existing is not null,
                    existing?.Id,
                    head.Branch,
                    Excerpt(head.FirstPrompt)));
            }
        }

        var result = new List<SessionImportFolderContract>(folders.Count);
        foreach (var folder in folders)
        {
            folder.Value.Sort(static (left, right) => right.LastActivityAt.CompareTo(left.LastActivityAt));
            var classified = await ClassifyAsync(folder.Key, folder.Value, cancellationToken);
            if (classified.State != SessionImportFolderStateContract.Registered && IsLaneforgeWorktree(folder.Key))
            {
                continue;
            }

            result.Add(classified);
        }

        result.Sort(static (left, right) => right.Sessions[0].LastActivityAt.CompareTo(left.Sessions[0].LastActivityAt));
        return new ScanSessionsResponse(result);
    }

    private async Task<SessionImportFolderContract> ClassifyAsync(string path, IReadOnlyList<SessionImportCandidateContract> sessions, CancellationToken cancellationToken)
    {
        var match = await lanes.MatchAsync(path, cancellationToken);
        if (match.State == SessionImportFolderStateContract.Registered)
        {
            return new SessionImportFolderContract(path, match.State, match.RepositoryId, match.LaneId, match.RepositoryPath, sessions);
        }

        if (!Directory.Exists(path))
        {
            return new SessionImportFolderContract(path, SessionImportFolderStateContract.Missing, null, null, null, sessions);
        }

        try
        {
            var location = await git.LocateAsync(path, null, cancellationToken);
            return new SessionImportFolderContract(path, SessionImportFolderStateContract.GitRepository, null, null, location.MainWorktreePath, sessions);
        }
        catch (LaneforgeException)
        {
            return new SessionImportFolderContract(path, SessionImportFolderStateContract.NotGit, null, null, null, sessions);
        }
    }

    private bool IsLaneforgeWorktree(string path) => paths.IsSameOrUnder(path, paths.Normalize(directories.Worktrees));

    private static IEnumerable<ObservedSessionHead> Newest(IReadOnlyList<ObservedSessionHead> heads)
    {
        var sorted = new List<ObservedSessionHead>(heads);
        sorted.Sort(static (left, right) => right.LastActivityAt.CompareTo(left.LastActivityAt));
        return sorted;
    }

    private static string Key(string agentId, string externalSessionId) => agentId + "\n" + externalSessionId;

    private static string? Excerpt(string? prompt) =>
        prompt is { Length: > ExcerptLength } ? $"{prompt[..ExcerptLength]}…" : prompt;
}
