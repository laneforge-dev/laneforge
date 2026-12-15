using Mediator;

namespace Laneforge.Benchmarks.Baseline.App;

public sealed record BenchmarkCommand(string Name) : ICommand<int>;
