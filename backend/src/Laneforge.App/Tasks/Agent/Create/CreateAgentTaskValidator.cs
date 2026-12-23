using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;
using Laneforge.Contracts.Tasks.Models;

namespace Laneforge.App.Tasks.Agent.Create;

internal sealed class CreateAgentTaskValidator : IValidator<CreateAgentTaskCommand>
{
    public void Validate(CreateAgentTaskCommand command, ref ValidationErrors errors)
    {
        AgentCallerRules.Validate(command.Caller, ref errors);
        TaskLimits.Title(command.Title, ref errors);
        TaskLimits.Description(command.Description, ref errors);
        TaskLimits.Labels(command.Labels, ref errors);
        errors.Require(command.Priority is null || ValidationRules.IsDefined(command.Priority.Value), nameof(command.Priority), ValidationTexts.NotAllowed<TaskPriorityContract>("Priority"));
    }
}
