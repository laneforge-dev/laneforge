namespace Laneforge.Agents.Exceptions;

public sealed class AgentHookPayloadException(AgentId agent, AgentHookKind kind, HookPayloadProblem problem)
    : LaneforgeException(LaneforgeErrorKind.Invalid, "Invalid hook payload", AgentsErrorCodes.HookInvalidPayload, $"The {agent} {kind.ToText()} hook payload is invalid: {Explain(problem)}")
{
    public AgentId Agent { get; } = agent;
    public AgentHookKind HookKind { get; } = kind;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "agentId", agent.Value }, { "hook", kind.ToText() }, { ErrorValues.Reason, problem.ToText() } };

    private static string Explain(HookPayloadProblem problem) =>
        problem == HookPayloadProblem.PathMissing ? "path is required." : "The hook payload is not a JSON object.";
}
