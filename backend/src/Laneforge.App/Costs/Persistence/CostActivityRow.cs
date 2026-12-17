using Laneforge.App.Persistence;

namespace Laneforge.App.Costs.Persistence;

internal sealed class CostActivityRow
{
    public Guid SessionId { get; set; }

    public long Sequence { get; set; }

    public string Kind { get; set; } = "";

    public DateTimeOffset CreatedAt { get; set; }

    public string? ToolUseId { get; set; }

    public string? ToolName { get; set; }

    public string? ToolCategory { get; set; }

    public string? FilePath { get; set; }

    public string? ToolInput { get; set; }

    public int ResultLength { get; set; }

    public bool IsError { get; set; }

    public static CostActivityRow Read(ref StoreRowReader row) => new()
    {
        SessionId = row.Get<Guid>(0),
        Sequence = row.Get<long>(1),
        Kind = row.Get<string>(2),
        CreatedAt = row.Get<DateTimeOffset>(3),
        ToolUseId = row.GetString(4),
        ToolName = row.GetString(5),
        ToolCategory = row.GetString(6),
        FilePath = row.GetString(7),
        ToolInput = row.GetString(8),
        ResultLength = row.Get<int>(9),
        IsError = row.Get<bool>(10)
    };
}
