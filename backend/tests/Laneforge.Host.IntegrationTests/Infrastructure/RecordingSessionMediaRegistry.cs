using System.Collections.Concurrent;
using Laneforge.Core.Abstraction.Media;
using Laneforge.Core.Media.Models;

namespace Laneforge.Host.IntegrationTests.Infrastructure;

internal sealed class RecordingSessionMediaRegistry : ISessionMediaRegistry
{
    public ConcurrentQueue<(Guid SessionId, long EventSequence, MediaCapture Capture, Guid MediaId)> Registered { get; } = new();

    public Task<IReadOnlyList<MediaReference>> RegisterAsync(
        Guid sessionId,
        long eventSequence,
        IReadOnlyList<MediaCapture> captures,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<MediaReference> references =
        [
            .. captures.Select(capture =>
            {
                var id = Guid.NewGuid();
                Registered.Enqueue((sessionId, eventSequence, capture, id));
                return new MediaReference(
                    id,
                    capture.Kind,
                    capture.Source,
                    capture.Name,
                    capture.MediaType ?? "application/octet-stream",
                    capture.Content?.LongLength,
                    capture.Path,
                    capture.Caption,
                    capture.Line);
            })
        ];
        return Task.FromResult(references);
    }

    public Task<MediaPage> ListAsync(Guid sessionId, MediaQuery query, CancellationToken cancellationToken) =>
        Task.FromResult(new MediaPage([], null, 0));

    public Task<SessionMedia?> FindAsync(Guid sessionId, Guid mediaId, CancellationToken cancellationToken) =>
        Task.FromResult<SessionMedia?>(null);
}
