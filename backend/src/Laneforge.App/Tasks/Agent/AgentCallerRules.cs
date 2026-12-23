using Laneforge.App.Mediator;

namespace Laneforge.App.Tasks.Agent;

internal static class AgentCallerRules
{
    public static void Validate(AgentCaller caller, ref ValidationErrors errors)
    {
        errors.Require(ValidationRules.NotEmpty(caller.AgentId), "AgentId", ValidationTexts.Required("Agent id cannot be empty."));
        errors.Require(ValidationRules.NotEmpty(caller.SessionId), "SessionId", ValidationTexts.Required("Session id cannot be empty."));
    }
}
