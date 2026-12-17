using Laneforge.Testing.Texts;
using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;

namespace Laneforge.App.UnitTests.Mediator;

internal sealed class NameValidator : IValidator<TestCommand>
{
    public void Validate(TestCommand message, ref ValidationErrors errors) =>
        errors.Require(ValidationRules.NotEmpty(message.Name), nameof(TestCommand.Name), TestText.Of("Name is required."));
}
