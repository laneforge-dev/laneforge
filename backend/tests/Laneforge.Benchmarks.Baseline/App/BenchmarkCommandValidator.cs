using Laneforge.Host.Common.Validation;

namespace Laneforge.Benchmarks.Baseline.App;

internal sealed class BenchmarkCommandValidator : Validator<BenchmarkCommand>
{
    public override void Validate(BenchmarkCommand instance, ValidationErrors errors) =>
        errors.Require(ValidationRules.NotEmpty(instance.Name), nameof(BenchmarkCommand.Name), "Name is required.");
}
