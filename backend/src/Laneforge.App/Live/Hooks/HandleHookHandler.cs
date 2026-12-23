using Laneforge.Agents.Abstraction;
using Laneforge.Agents.Models.Hooks;
using Laneforge.App.Abstraction.Live;
using Laneforge.App.Sessions.Models;
using Laneforge.App.Sessions.Observed;
using Laneforge.App.Sessions.Runtime;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.App.Sessions.Share;
using Laneforge.Common.Abstraction.Memory;
using Mediator;

namespace Laneforge.App.Live.Hooks;

internal sealed class HandleHookHandler(
    IAgentFactory agents,
    ObservedIngestion ingestion,
    PendingInputHooks pendingInputs,
    LiveChannelHooks channels,
    ShareFile share,
    LiveSessions liveSessions,
    IBufferPool pool) : ICommandHandler<HandleHookCommand, HookReply>
{
    public async ValueTask<HookReply> Handle(HandleHookCommand command, CancellationToken cancellationToken)
    {
        var agent = agents.Get(command.AgentId);
        var request = agent.Hooks.Parse(command.HookKind, command.Body);
        var session = await ingestion.FindForHookAsync(agent, request.ExternalSessionId, cancellationToken);
        var result = session is null
            ? DefaultHookResult.Instance
            : await ReactAsync(agent, session, request, cancellationToken);
        if (result is RetryHookResult)
        {
            return new HookReply(HookReplyStatus.Retry, null);
        }

        var output = pool.Rent<byte>(512);
        try
        {
            agent.Hooks.Format(request, result, output);
        }
        catch
        {
            output.Dispose();
            throw;
        }

        if (output.Length == 0)
        {
            output.Dispose();
            return new HookReply(HookReplyStatus.Default, null);
        }

        return new HookReply(HookReplyStatus.Answered, output);
    }

    private Task<AgentHookResult> ReactAsync(IAgent agent, AgentSessionRecord session, AgentHookRequest request, CancellationToken cancellationToken) => request switch
    {
        SessionStartedHookRequest => channels.ConnectAsync(agent, session, cancellationToken),
        SessionEndedHookRequest => channels.DisconnectAsync(agent, session, cancellationToken),
        TurnStoppedHookRequest stopped => channels.TurnStoppedAsync(agent, session, stopped, cancellationToken),
        WaitingHookRequest or InputRequestedHookRequest when IsRunByApp(session) => Task.FromResult<AgentHookResult>(DefaultHookResult.Instance),
        WaitingHookRequest => channels.WaitAsync(agent, session, cancellationToken),
        InputRequestedHookRequest input => pendingInputs.AskAsync(session, input, cancellationToken),
        NoticeOpenedHookRequest notice => pendingInputs.NoticeAsync(session, notice, cancellationToken),
        NoticeClosedHookRequest notice => pendingInputs.CloseNoticeAsync(session, notice, cancellationToken),
        ToolResolvedHookRequest tool => pendingInputs.CloseToolAsync(session, tool, cancellationToken),
        InputsClosedHookRequest closed => pendingInputs.CloseAllAsync(session, closed, cancellationToken),
        ShareFileHookRequest shareFile => share.HandleAsync(agent, session, shareFile, cancellationToken),
        _ => Task.FromResult<AgentHookResult>(DefaultHookResult.Instance)
    };

    private bool IsRunByApp(AgentSessionRecord session) =>
        session.Kind == AgentSessionKindContract.Managed && liveSessions.IsLive(session.Id);
}
