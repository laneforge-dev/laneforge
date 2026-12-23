using Laneforge.Agents.Abstraction.Parts;
using Laneforge.Agents.Models.Catalog;
using Laneforge.Agents.Models.Identity;

namespace Laneforge.Testing.Agents;

public sealed class FakeAgentModels : IAgentModels
{
    public AgentModelCatalog Catalog { get; set; } = AgentModelCatalog.Unavailable;

    public Exception? Failure { get; set; }

    public int Calls { get; private set; }

    public Task<AgentModelCatalog> ListAsync(AgentSettings settings, CancellationToken cancellationToken)
    {
        Calls++;
        return Failure is { } failure ? Task.FromException<AgentModelCatalog>(failure) : Task.FromResult(Catalog);
    }
}
