using Laneforge.Host.Features.Settings.Extensions;

namespace Laneforge.Host.Features.Agents.Services;

[ScopedService]
internal sealed class SessionRepositoryBackfill(
    ILaneforgeDatabase database,
    AgentRepositoryResolver repositoryResolver,
    AgentSessionWriter writer)
{
    public async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        if ((await database.Settings.GetAllAsync(cancellationToken)).ContainsKey(SettingKeys.SessionRepositoriesAttached))
        {
            return;
        }

        var unattached = (await database.AgentSessions.NewestFirst().ToListAsync(cancellationToken))
            .Where(session => session.RepositoryId is null)
            .GroupBy(session => session.Cwd, StringComparer.Ordinal);
        foreach (var folder in unattached)
        {
            var (repositoryId, laneId) = await repositoryResolver.ResolveAsync(folder.Key, cancellationToken);
            if (repositoryId is null)
            {
                continue;
            }

            foreach (var session in folder)
            {
                await writer.UpdateAsync(
                    session.Id,
                    fresh => fresh.RepositoryId is null ? fresh with { RepositoryId = repositoryId, LaneId = laneId } : fresh,
                    cancellationToken);
            }
        }

        await database.SaveSettingAsync(SettingKeys.SessionRepositoriesAttached, "true", cancellationToken);
    }
}
