using Laneforge.Agents.Abstraction;
using Laneforge.Agents.Models.Events;
using Laneforge.Agents.Models.Hooks;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Media;
using Laneforge.App.Runtime.LockKeys;
using Laneforge.App.Sessions.Models;
using Laneforge.App.Sessions.Persistence;
using Laneforge.App.Sessions.Runtime;
using Laneforge.Common.Abstraction.Environment;
using Laneforge.Common.Abstraction.Runtime;

namespace Laneforge.App.Sessions.Share;

[ScopedService]
internal sealed class ShareFile(IUnitOfWorkFactory unitOfWork, SessionMediaRegistry media, IRuntimeLocks locks, IUserEnvironment environment)
{
    public async Task<AgentHookResult> HandleAsync(IAgent agent, AgentSessionRecord session, ShareFileHookRequest request, CancellationToken cancellationToken)
    {
        AgentMediaCapture capture;
        try
        {
            capture = await SharedFileReader.ReadAsync(request.Path, request.Caption, environment.Home, [session.Cwd, request.Cwd], cancellationToken);
        }
        catch (LaneforgeException exception) when (exception is ShareFileNotFoundException or SharedFileNotRegularException)
        {
            return new AnswerHookResult(null, new ShareFileAnswer(null, exception.Message));
        }

        var prepared = await media.PrepareAsync([capture], cancellationToken);
        using var writeLease = await locks.AcquireAsync(new SessionWriteLock(session.Id), cancellationToken);
        await using var work = unitOfWork.Begin();
        var current = await work.Store.AgentSessions.GetRequiredAsync(session.Id, cancellationToken);
        var batch = await media.BeginAsync(work, current, cancellationToken);
        var references = batch.Register(Math.Max(batch.NextEventSequence - 1, 0), prepared);
        batch.Complete();
        await work.CommitAsync(cancellationToken);
        return new AnswerHookResult(null, new ShareFileAnswer(references.Count > 0 ? references[0].Id : null, null));
    }
}
