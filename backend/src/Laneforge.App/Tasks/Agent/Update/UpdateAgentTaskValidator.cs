using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;

namespace Laneforge.App.Tasks.Agent.Update;

internal sealed class UpdateAgentTaskValidator : IValidator<UpdateAgentTaskCommand>
{
    public void Validate(UpdateAgentTaskCommand command, ref ValidationErrors errors)
    {
        AgentCallerRules.Validate(command.Caller, ref errors);
        if (command.Title is not null)
        {
            TaskLimits.Title(command.Title, ref errors);
        }

        TaskLimits.Description(command.Description, ref errors);
    }
}
