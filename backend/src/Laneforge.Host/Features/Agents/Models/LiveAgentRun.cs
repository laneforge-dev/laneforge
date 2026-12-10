using System.Collections.Concurrent;

namespace Laneforge.Host.Features.Agents.Models;

internal sealed class LiveAgentRun(IAgentRun run, string mode, AgentVendor vendor)
{
    public IAgentRun Run { get; } = run;

    public AgentVendor Vendor { get; } = vendor;

    public string Mode { get; set; } = mode;

    public ConcurrentDictionary<string, Guid> PendingInputs { get; } = new(StringComparer.Ordinal);

    public bool Replacing { get; set; }

    public bool ShuttingDown { get; set; }

    public Task Pump { get; set; } = Task.CompletedTask;
}
