using Mediator;

namespace Laneforge.Benchmarks.App;

public sealed record BenchmarkCommand(string Name) : ICommand<int>;
