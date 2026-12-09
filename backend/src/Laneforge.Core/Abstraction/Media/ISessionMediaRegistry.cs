using Laneforge.Core.Media.Models;

namespace Laneforge.Core.Abstraction.Media;

internal interface ISessionMediaRegistry
{
    Task<IReadOnlyList<MediaReference>> RegisterAsync(
        Guid sessionId,
        long eventSequence,
        IReadOnlyList<MediaCapture> captures,
        CancellationToken cancellationToken);

    Task<MediaPage> ListAsync(Guid sessionId, MediaQuery query, CancellationToken cancellationToken);

    Task<SessionMedia?> FindAsync(Guid sessionId, Guid mediaId, CancellationToken cancellationToken);
}
