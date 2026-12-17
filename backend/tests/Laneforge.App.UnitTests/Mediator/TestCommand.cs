using Mediator;

namespace Laneforge.App.UnitTests.Mediator;

public sealed record TestCommand(string Name, int Count) : ICommand<int>;
