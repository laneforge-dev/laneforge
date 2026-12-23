using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;

namespace Laneforge.App.Tasks.Agent.Attach;

internal sealed class AttachAgentTaskFileValidator : IValidator<AttachAgentTaskFileCommand>
{
    public void Validate(AttachAgentTaskFileCommand command, ref ValidationErrors errors)
    {
        AgentCallerRules.Validate(command.Caller, ref errors);
        errors.Require(ValidationRules.NotEmpty(command.Path), nameof(command.Path), ValidationTexts.PathRequired);
    }
}
