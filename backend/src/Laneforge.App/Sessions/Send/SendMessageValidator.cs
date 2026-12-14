using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;

namespace Laneforge.App.Sessions.Send;

internal sealed class SendMessageValidator : IValidator<SendMessageCommand>
{
    public void Validate(SendMessageCommand command, ref ValidationErrors errors) =>
        errors.Require(
            ValidationRules.NotEmpty(command.Prompt) || command.AttachmentIds.Count > 0,
            nameof(command.Prompt),
            "Prompt cannot be empty without attachments.");
}
