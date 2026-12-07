using Laneforge.Core.Lanes;

namespace Laneforge.Host.Features.Agents.Endpoints.StartAgent;

[SingletonService(typeof(IValidator<StartAgentCommand>))]
internal sealed class StartAgentCommandValidator : Validator<StartAgentCommand>
{
    public override void Validate(StartAgentCommand command, ValidationErrors errors)
    {
        errors.Require(
            command.Vendor is not { } vendor || ValidationRules.IsDefined(vendor),
            nameof(command.Vendor),
            "Vendor is unknown.");

        errors.Require(
            ValidationRules.NotEmpty(command.RepositoryId),
            nameof(command.RepositoryId),
            "Repository id cannot be empty.");

        errors.Require(
            LaneNameRules.IsValid(command.LaneName),
            nameof(command.LaneName),
            "Lane name must be 1-64 lowercase letters, digits and dashes, starting with a letter or digit.");

        errors.Require(
            ValidationRules.NotEmpty(command.Prompt) || command.AttachmentIds.Count > 0,
            nameof(command.Prompt),
            "Prompt cannot be empty without attachments.");

        errors.Require(
            command.BaseBranch is null || ValidationRules.NotEmpty(command.BaseBranch),
            nameof(command.BaseBranch),
            "Base branch cannot be blank.");

        errors.Require(
            command.Mode is null || AgentModes.All.Contains(command.Mode),
            nameof(command.Mode),
            $"Mode must be one of: {string.Join(", ", AgentModes.All)}.");
    }
}
