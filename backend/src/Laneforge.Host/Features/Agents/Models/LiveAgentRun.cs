using System.Collections.Concurrent;

namespace Laneforge.Host.Features.Agents.Models;

internal sealed class LiveAgentRun(IAgentRun run, string mode, AgentVendor vendor)
{
    public IAgentRun Run { get; } = run;

    public AgentVendor Vendor { get; } = vendor;

    public string Mode { get; set; } = mode;

    public ConcurrentDictionary<string, Guid> PendingInputs { get; } = new(StringComparer.Ordinal);

    public string? LastText { get; set; }

    public bool Replacing { get; set; }

    public Task Pump { get; set; } = Task.CompletedTask;
}
