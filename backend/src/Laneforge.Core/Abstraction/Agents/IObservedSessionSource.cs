using Laneforge.Core.Agents.Observed.Models;

namespace Laneforge.Core.Abstraction.Agents;

[RegisterImplementations(RegistrationLifetime.Singleton)]
internal interface IObservedSessionSource
{
    AgentVendor Vendor { get; }

    IReadOnlyList<string> FindLogFiles(DateTimeOffset modifiedAfter);

    ObservedLogChunk Parse(IReadOnlyList<string> lines);
}
