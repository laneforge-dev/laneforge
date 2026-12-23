using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;

namespace Laneforge.App.Tasks.Agent.Get;

internal sealed class GetAgentTaskValidator : IValidator<GetAgentTaskQuery>
{
    public void Validate(GetAgentTaskQuery query, ref ValidationErrors errors) => AgentCallerRules.Validate(query.Caller, ref errors);
}
