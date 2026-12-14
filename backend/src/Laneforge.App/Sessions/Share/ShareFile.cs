using Laneforge.Agents.Abstraction;
using Laneforge.Agents.Models.Events;
using Laneforge.Agents.Models.Hooks;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Media;
using Laneforge.App.Sessions.Models;
using Laneforge.App.Sessions.Persistence;
using Laneforge.App.Sessions.Runtime;

namespace Laneforge.App.Sessions.Share;

[ScopedService]
internal sealed class ShareFile(IUnitOfWorkFactory unitOfWork, SessionMediaRegistry media, SessionLocks locks)
{
    public async Task<AgentHookResult> HandleAsync(IAgent agent, AgentSessionRecord session, ShareFileHookRequest request, CancellationToken cancellationToken)
    {
        AgentMediaCapture capture;
        try
        {
            capture = await SharedFileReader.ReadAsync(request.Path, request.Caption, [session.Cwd, request.Cwd], cancellationToken);
        }
        catch (LaneforgeException exception) when (exception is ShareFileNotFoundException or SharedFileNotRegularException)
        {
            return new AnswerHookResult(null, new ShareFileAnswer(null, exception.Message));
        }

        using var writeLease = await locks.Write.AcquireAsync(session.Id, cancellationToken);
        await using var work = unitOfWork.Begin();
        var current = await work.Store.AgentSessions.GetRequiredAsync(session.Id, cancellationToken);
        var latest = await work.Store.AgentEvents.NextSequenceAsync(current.Id, cancellationToken) - 1;
        var mediaId = await media.RegisterAsync(work, current, capture, Math.Max(latest, 0), cancellationToken);
        await work.CommitAsync(cancellationToken);
        return new AnswerHookResult(null, new ShareFileAnswer(mediaId, null));
    }
}
