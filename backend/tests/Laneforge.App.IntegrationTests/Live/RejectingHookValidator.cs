using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Live.Hooks;
using Laneforge.App.Mediator;

namespace Laneforge.App.IntegrationTests.Live;

internal sealed class RejectingHookValidator : IValidator<HandleHookCommand>
{
    public void Validate(HandleHookCommand message, ref ValidationErrors errors) =>
        errors.Require(!message.Body.IsEmpty, nameof(HandleHookCommand.Body), "Body is required.");
}
