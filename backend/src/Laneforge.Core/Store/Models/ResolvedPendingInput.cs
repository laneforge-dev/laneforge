using Laneforge.Generators;

namespace Laneforge.Core.Store.Models;

[StoreTable("resolved_pending_inputs")]
[StoreForeignKey(nameof(SessionId), typeof(AgentSession), OnDelete = StoreDelete.Cascade)]
[StoreIndex(nameof(ResolvedAt))]
internal sealed record ResolvedPendingInput
{
    public ResolvedPendingInput()
    {
    }

    public ResolvedPendingInput(
        Guid id,
        Guid sessionId,
        string kind,
        string source,
        string status,
        string? decision,
        string title,
        string? detail,
        string? reason,
        string? toolName,
        bool isSubagent,
        DateTimeOffset createdAt,
        DateTimeOffset resolvedAt)
    {
        Id = id;
        SessionId = sessionId;
        Kind = kind;
        Source = source;
        Status = status;
        Decision = decision;
        Title = title;
        Detail = detail;
        Reason = reason;
        ToolName = toolName;
        IsSubagent = isSubagent;
        CreatedAt = createdAt;
        ResolvedAt = resolvedAt;
    }

    [StoreKey]
    public Guid Id { get; set; }

    public Guid SessionId { get; set; }

    public string Kind { get; set; } = "";

    public string Source { get; set; } = "";

    public string Status { get; set; } = "";

    public string? Decision { get; set; }

    public string Title { get; set; } = "";

    public string? Detail { get; set; }

    public string? Reason { get; set; }

    public string? ToolName { get; set; }

    [StoreDefault("0")]
    public bool IsSubagent { get; set; }

    public DateTimeOffset CreatedAt { get; set => field = value.ToUniversalTime(); }

    public DateTimeOffset ResolvedAt { get; set => field = value.ToUniversalTime(); }
}
