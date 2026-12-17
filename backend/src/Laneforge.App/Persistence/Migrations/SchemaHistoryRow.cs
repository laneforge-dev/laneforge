namespace Laneforge.App.Persistence.Migrations;

internal sealed class SchemaHistoryRow
{
    public string File { get; set; } = "";

    public DateTimeOffset StartedAt { get; set; }

    public DateTimeOffset? FinishedAt { get; set; }
}
