using Laneforge.App.Abstraction.Persistence;

namespace Laneforge.App.Media;

[ScopedService]
internal sealed class MediaFiles(ILaneforgeStore store, SessionMediaRegistry registry)
{
    public async Task<string> ExistingPathAsync(Guid sessionId, Guid mediaId, CancellationToken cancellationToken)
    {
        var media = await registry.FindAsync(store, sessionId, mediaId, cancellationToken) ?? throw new MediaNotFoundException(mediaId);
        return media.Path is { } path && File.Exists(path) ? path : throw new MediaFileMissingException(mediaId);
    }
}
