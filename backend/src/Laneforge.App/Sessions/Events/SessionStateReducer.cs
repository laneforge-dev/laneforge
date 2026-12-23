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
                if (!IsRunning(session.Status))
                {
                    session.RunPurpose = null;
                }

                break;
            case InputRequested:
                session.RunPurpose = null;
                break;
            case TextReceived:
                session.LastTextSequence = sequence;
                break;
            case UsageReported { Cost: { TotalUsd: null, TurnUsd: null } }:
                break;
            case UsageReported usage:
                SessionCosts.AddTurn(session, usage.Cost);
                break;
            case ModeChanged mode:
                session.Mode = mode.Mode;
                break;
            case SessionCleared:
                SessionCosts.StartAgentSession(session);
                session.ExternalSessionId = null;
                session.LastTextSequence = null;
                session.LastResponseSequence = null;
                session.ReviewedSequence = null;
                session.Status = AgentSessionStatusContract.Idle;
                session.RunPurpose = null;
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

    private static bool IsRunning(AgentSessionStatusContract status) =>
        status is AgentSessionStatusContract.Starting or AgentSessionStatusContract.Running;

    public static void EndTurn(AgentSessionRecord session)
    {
        if (session.LastTextSequence is { } text && (session.LastResponseSequence ?? -1) < text)
        {
            session.LastResponseSequence = text;
        }
    }
}
