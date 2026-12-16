using Laneforge.Agents.Models.Events;
using Laneforge.App.Mappers;
using Laneforge.App.Sessions.Models;
using Laneforge.App.Sessions.Verification;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Sessions.Events;

internal static class SessionStateReducer
{
    public static void Apply(AgentSessionRecord session, AgentEvent agentEvent, long sequence, DateTimeOffset now)
    {
        switch (agentEvent)
        {
            case PromptSent:
                session.Status = AgentSessionStatusContract.Running;
                session.ReviewedSequence = session.LastResponseSequence;
                session.LastTextSequence = null;
                break;
            case StatusChanged changed:
                session.Status = Mapper.Map(changed.Status);
                session.ExternalSessionId = changed.ExternalSessionId ?? session.ExternalSessionId;
                break;
            case TextReceived:
                session.LastTextSequence = sequence;
                break;
            case UsageReported usage:
                session.TotalCostUsd = usage.Cost.TotalUsd ?? (session.TotalCostUsd ?? 0) + (usage.Cost.TurnUsd ?? 0);
                session.CostEstimated = usage.Cost.Source == AgentCostSource.Estimated;
                break;
            case ModeChanged mode:
                session.Mode = mode.Mode;
                break;
            case SessionCleared:
                session.ExternalSessionId = null;
                session.LastTextSequence = null;
                session.LastResponseSequence = null;
                session.ReviewedSequence = null;
                session.Status = AgentSessionStatusContract.Idle;
                break;
            case ToolStarted started:
                VerificationStep.Start(session, started);
                break;
            case ToolFinished finished:
                VerificationStep.Finish(session, finished, now);
                break;
        }

        session.UpdatedAt = now;
    }

    public static void EndTurn(AgentSessionRecord session)
    {
        if (session.LastTextSequence is { } text && (session.LastResponseSequence ?? -1) < text)
        {
            session.LastResponseSequence = text;
        }
    }
}
