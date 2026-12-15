using BenchmarkDotNet.Attributes;
using Laneforge.Host.Common.Behaviours;
using Laneforge.Host.Common.Validation;
using Mediator;

namespace Laneforge.Benchmarks.Baseline.App;

[Scenario("ValidationBehaviour.Handle")]
public class ValidationBehaviourBenchmarks : BenchmarkBase
{
    private static readonly BenchmarkCommand Valid = new("name");
    private static readonly BenchmarkCommand Invalid = new("");
    private static readonly MessageHandlerDelegate<BenchmarkCommand, int> Next = static (_, _) => ValueTask.FromResult(1);

    private ValidationBehaviour<BenchmarkCommand, int> _none = null!;
    private ValidationBehaviour<BenchmarkCommand, int> _one = null!;

    [GlobalSetup]
    public void Setup()
    {
        _none = new ValidationBehaviour<BenchmarkCommand, int>([]);
        _one = new ValidationBehaviour<BenchmarkCommand, int>([new BenchmarkCommandValidator()]);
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
        catch (ValidationException validation)
        {
            return validation.Errors.Count;
        }
    }
}
