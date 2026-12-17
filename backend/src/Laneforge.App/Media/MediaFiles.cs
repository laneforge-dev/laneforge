using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Media.Models;
using Laneforge.Contracts.Media.Models;

namespace Laneforge.App.Media;

[ScopedService]
internal sealed class MediaFiles(ILaneforgeStore store, SessionMediaRegistry registry)
{
    public static bool IsMissing(SessionMediaRecord record) =>
        record.Kind == AgentMediaKindContract.File && (record.Path is null || !File.Exists(record.Path));

    public async Task<string> ExistingPathAsync(Guid sessionId, Guid mediaId, CancellationToken cancellationToken)
    {
        var media = await registry.FindAsync(store, sessionId, mediaId, cancellationToken) ?? throw new MediaNotFoundException(mediaId);
        return media.Path is { } path && File.Exists(path) ? path : throw new MediaFileMissingException(mediaId);
    }
}
