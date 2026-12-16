using Laneforge.Testing.Texts;
using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;

namespace Laneforge.Benchmarks.App;

internal sealed class BenchmarkCommandValidator : IValidator<BenchmarkCommand>
{
    public void Validate(BenchmarkCommand message, ref ValidationErrors errors) =>
        errors.Require(ValidationRules.NotEmpty(message.Name), nameof(BenchmarkCommand.Name), TestText.Of("Name is required."));
}
