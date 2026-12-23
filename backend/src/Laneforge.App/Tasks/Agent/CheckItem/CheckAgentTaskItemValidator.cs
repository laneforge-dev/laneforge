using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;

namespace Laneforge.App.Tasks.Agent.CheckItem;

internal sealed class CheckAgentTaskItemValidator : IValidator<CheckAgentTaskItemCommand>
{
    public void Validate(CheckAgentTaskItemCommand command, ref ValidationErrors errors)
    {
        AgentCallerRules.Validate(command.Caller, ref errors);
        errors.Require(command.Index >= 0, nameof(command.Index), ValidationTexts.Negative("Index"));
    }
}
