using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Abstraction;
using Laneforge.Agents.Models.Sessions;
using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;
using Laneforge.App.Sessions.Models;

namespace Laneforge.App.Sessions.Start;

internal sealed class StartSessionValidator(IAgentFactory agents) : IValidator<StartSessionCommand>
{
    public void Validate(StartSessionCommand command, ref ValidationErrors errors)
    {
        errors.Require(command.AgentId is null || IsKnown(command.AgentId), nameof(command.AgentId), ValidationTexts.Unknown("Agent", command.AgentId));
        errors.Require(ValidationRules.NotEmpty(command.LaneId), nameof(command.LaneId), ValidationTexts.Required("Lane id cannot be empty."));
        errors.Require(
            ValidationRules.NotEmpty(command.Prompt) || command.AttachmentIds.Count > 0,
            nameof(command.Prompt),
            ValidationTexts.PromptEmpty);
        errors.Require(
            command.Mode is null || AgentModes.All.Contains(command.Mode),
            nameof(command.Mode),
            ValidationTexts.NotAllowed("Mode", AgentModes.All));
        SessionModelRules.Validate(command.Model, command.Effort, ref errors);
    }

    private bool IsKnown(string agentId)
    {
        foreach (var agent in agents.All)
        {
            if (string.Equals(agent.Descriptor.Id.Value, agentId, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }
}
