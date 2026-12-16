using Laneforge.Testing.Texts;
using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;

namespace Laneforge.App.UnitTests.Mediator;

internal sealed class CountValidator : IValidator<TestCommand>
{
    public void Validate(TestCommand message, ref ValidationErrors errors) =>
        errors.Require(ValidationRules.InRange(message.Count, 1, 10), nameof(TestCommand.Count), TestText.Of("Count must be between 1 and 10."));
}
