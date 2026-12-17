using Laneforge.App.Sessions.Models;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.Contracts.Sessions.Models;

namespace Laneforge.App.Sessions.PendingInputs.Models;

[StoreTable("resolved_pending_inputs")]
[StoreForeignKey(nameof(SessionId), typeof(AgentSessionRecord), OnDelete = StoreDelete.Cascade)]
[StoreForeignKey(nameof(LaneId), typeof(LaneRecord), OnDelete = StoreDelete.Cascade)]
[StoreIndex(nameof(ResolvedAt))]
[StoreIndex(nameof(SessionId))]
internal sealed class ResolvedPendingInputRecord
{
    [StoreKey]
    public Guid Id { get; set; }

    public Guid SessionId { get; set; }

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

    public DateTimeOffset CreatedAt { get; set => field = value.ToUniversalTime(); }

    public DateTimeOffset ResolvedAt { get; set => field = value.ToUniversalTime(); }
}
