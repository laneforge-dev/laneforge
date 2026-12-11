namespace Laneforge.Core.Store.Queries;

internal static class StoreFinders
{
    public static Task<StoredRepository?> FindAsync(
        this IQueryable<StoredRepository> repositories,
        Guid id,
        CancellationToken cancellationToken) =>
        repositories.FirstOrDefaultAsync(repository => repository.Id == id, cancellationToken);

    public static Task<StoredRepository?> FindByPathAsync(
        this IQueryable<StoredRepository> repositories,
        string path,
        CancellationToken cancellationToken) =>
        repositories.FirstOrDefaultAsync(repository => repository.Path == path, cancellationToken);

    public static Task<StoredLane?> FindAsync(
        this IQueryable<StoredLane> lanes,
        Guid id,
        CancellationToken cancellationToken) =>
        lanes.FirstOrDefaultAsync(lane => lane.Id == id, cancellationToken);

    public static Task<AgentSession?> FindAsync(
        this IQueryable<AgentSession> sessions,
        Guid id,
        CancellationToken cancellationToken) =>
        sessions.FirstOrDefaultAsync(session => session.Id == id, cancellationToken);

    public static Task<AgentSession?> FindByExternalIdAsync(
        this IQueryable<AgentSession> sessions,
        AgentVendor vendor,
        string externalSessionId,
        CancellationToken cancellationToken) =>
        sessions.WithExternalId(vendor, externalSessionId).FirstOrDefaultAsync(cancellationToken);

    public static async Task<IReadOnlyDictionary<string, string>> GetAllAsync(
        this IQueryable<Setting> settings,
        CancellationToken cancellationToken) =>
        (await settings.ToListAsync(cancellationToken))
        .ToDictionary(setting => setting.Key, setting => setting.Value, StringComparer.Ordinal);

    public static Task<UsageLimitSnapshot?> FindAsync(
        this IQueryable<UsageLimitSnapshot> snapshots,
        AgentVendor provider,
        CancellationToken cancellationToken) =>
        snapshots.FirstOrDefaultAsync(snapshot => snapshot.Provider == provider, cancellationToken);

    public static Task<ObservedLogCursor?> FindAsync(
        this IQueryable<ObservedLogCursor> cursors,
        string path,
        CancellationToken cancellationToken) =>
        cursors.FirstOrDefaultAsync(cursor => cursor.Path == path, cancellationToken);

    public static Task<LiveMessage?> FindAsync(
        this IQueryable<LiveMessage> messages,
        Guid id,
        CancellationToken cancellationToken) =>
        messages.FirstOrDefaultAsync(message => message.Id == id, cancellationToken);
}
