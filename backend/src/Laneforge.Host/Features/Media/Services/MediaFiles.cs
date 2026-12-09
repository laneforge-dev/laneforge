using Laneforge.Core.Abstraction.Media;
using Laneforge.Core.Media.Models;
using Laneforge.Host.Features.Media.Exceptions;

namespace Laneforge.Host.Features.Media.Services;

[ScopedService]
internal sealed class MediaFiles(ISessionMediaRegistry registry)
{
    public static bool IsMissing(SessionMedia media) =>
        media.Kind == MediaKind.File && (media.Path is null || !File.Exists(media.Path));

    public async Task<SessionMedia> GetAsync(Guid agentId, Guid mediaId, CancellationToken cancellationToken) =>
        await registry.FindAsync(agentId, mediaId, cancellationToken) ?? throw new MediaNotFoundException(mediaId);

    public async Task<string> GetExistingPathAsync(Guid agentId, Guid mediaId, CancellationToken cancellationToken)
    {
        var media = await GetAsync(agentId, mediaId, cancellationToken);
        return media.Path is { } path && File.Exists(path) ? path : throw new MediaFileMissingException(mediaId);
    }
}
