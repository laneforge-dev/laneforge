using Laneforge.Core.Abstraction.Agents;
using Laneforge.Core.Agents.Models;
using Laneforge.Core.Store.Models;

namespace Laneforge.Host.IntegrationTests.Infrastructure;

internal sealed class ThrowingAgentVendor(AgentVendor vendor, Exception exception) : IAgentVendor
{
    public AgentVendor Vendor => vendor;

    public string DisplayName => "Throwing";

    public string ExecutableName => "throwing";

    public string StoredName => vendor == AgentVendor.Codex ? "codex" : "claude-code";

    public Task<IAgentRun> StartAsync(AgentStartRequest request, CancellationToken cancellationToken) =>
        Task.FromException<IAgentRun>(exception);
}
