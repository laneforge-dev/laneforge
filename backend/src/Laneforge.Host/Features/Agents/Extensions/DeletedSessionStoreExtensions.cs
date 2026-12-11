namespace Laneforge.Host.Features.Agents.Extensions;

internal static class DeletedSessionStoreExtensions
{
    extension(IStoreSet<DeletedSession> deletedSessions)
    {
        internal async Task<bool> ContainsAsync(AgentVendor vendor, string externalSessionId, CancellationToken cancellationToken) =>
            await deletedSessions.FirstOrDefaultAsync(
                deleted => deleted.Vendor == vendor && deleted.ExternalSessionId == externalSessionId,
                cancellationToken) is not null;

        internal async Task<IReadOnlySet<(AgentVendor Vendor, string ExternalSessionId)>> ListKeysAsync(CancellationToken cancellationToken) =>
            (await deletedSessions.ToListAsync(cancellationToken))
            .Select(deleted => (deleted.Vendor, deleted.ExternalSessionId))
            .ToHashSet();
    }
}
