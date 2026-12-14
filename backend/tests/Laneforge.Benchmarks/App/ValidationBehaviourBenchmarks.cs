using BenchmarkDotNet.Attributes;
using Laneforge.App.Abstraction.Validation;
using Laneforge.App.Mediator;
using Mediator;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Benchmarks.App;

public class ValidationBehaviourBenchmarks : BenchmarkBase
{
    private static readonly BenchmarkCommand Valid = new("name");
    private static readonly BenchmarkCommand Invalid = new("");
    private static readonly MessageHandlerDelegate<BenchmarkCommand, int> Next = static (_, _) => ValueTask.FromResult(1);

    private ServiceProvider _empty = null!;
    private ServiceProvider _withValidator = null!;
    private ValidationBehaviour<BenchmarkCommand, int> _none = null!;
    private ValidationBehaviour<BenchmarkCommand, int> _one = null!;

    [GlobalSetup]
    public void Setup()
    {
        _empty = new ServiceCollection().BuildServiceProvider();
        _withValidator = new ServiceCollection()
            .AddSingleton<IValidator<BenchmarkCommand>, BenchmarkCommandValidator>()
            .BuildServiceProvider();
        _none = new ValidationBehaviour<BenchmarkCommand, int>(new ValidatorRegistry(_empty));
        _one = new ValidationBehaviour<BenchmarkCommand, int>(new ValidatorRegistry(_withValidator));
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        _empty.Dispose();
        _withValidator.Dispose();
    }

    [Benchmark(Baseline = true)]
    public int LegacyOneValidValidator()
    {
        var validators = _withValidator.GetServices<IValidator<BenchmarkCommand>>().ToArray();
        var failures = new List<ValidationFailure>();
        foreach (var validator in validators)
        {
            var errors = new ValidationErrors();
            validator.Validate(Valid, ref errors);
            failures.AddRange(errors.Failures);
        }

        return failures.Count == 0 ? Next(Valid, CancellationToken.None).Result : 0;
    }

    [Benchmark]
    public int NoValidators() => _none.Handle(Valid, Next, CancellationToken.None).Result;

    [Benchmark]
    public int OneValidValidator() => _one.Handle(Valid, Next, CancellationToken.None).Result;

    [Benchmark]
    public int OneFailingValidator()
    {
        try
        {
            return _one.Handle(Invalid, Next, CancellationToken.None).Result;
        }
        catch (ValidationException exception)
        {
            return exception.Failures.Count;
        }
    }
}
