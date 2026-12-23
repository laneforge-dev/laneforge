using Laneforge.App.Sessions.Models;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Sessions.PendingInputs.Models;

[StoreTable("resolved_pending_inputs")]
internal sealed class ResolvedPendingInputRecord
{
    public Guid Id { get; set; }

    [StoreForeignKey(typeof(AgentSessionRecord), OnDelete = StoreDelete.Cascade)]
    [StoreIndex]
    public Guid SessionId { get; set; }

    [StoreForeignKey(typeof(LaneRecord), OnDelete = StoreDelete.Cascade)]
    [StoreIndex]
    public Guid LaneId { get; set; }

    public PendingInputKindContract Kind { get; set; }

    public PendingInputSourceContract Source { get; set; }

    public PendingInputStatusContract Status { get; set; }

    public PendingInputDecisionContract? Decision { get; set; }

    public PendingInputActionContract Action { get; set; }

    public string? Detail { get; set; }

    public string? Reason { get; set; }

    public string? WorkingDirectory { get; set; }

    public string? ToolName { get; set; }

    public bool IsSubagent { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    [StoreIndex]
    public DateTimeOffset ResolvedAt { get; set; }
}
