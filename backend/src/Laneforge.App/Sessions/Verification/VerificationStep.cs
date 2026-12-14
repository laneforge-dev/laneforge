using Laneforge.Agents.Models.Events;
using Laneforge.App.Sessions.Models;

namespace Laneforge.App.Sessions.Verification;

internal static class VerificationStep
{
    public static void Start(AgentSessionRecord session, ToolStarted started)
    {
        if (VerificationCommands.Find(started.Call) is { } command)
        {
            session.PendingVerificationToolUseId = started.Call.ToolUseId;
            session.PendingVerificationCommand = command;
        }
    }

    public static void Finish(AgentSessionRecord session, ToolFinished finished, DateTimeOffset now)
    {
        if (session.PendingVerificationToolUseId is null || session.PendingVerificationToolUseId != finished.ToolUseId)
        {
            return;
        }

        session.LastVerificationCommand = session.PendingVerificationCommand;
        session.LastVerificationPassed = !finished.IsError;
        session.LastVerificationAt = now;
        session.PendingVerificationToolUseId = null;
        session.PendingVerificationCommand = null;
    }
}
