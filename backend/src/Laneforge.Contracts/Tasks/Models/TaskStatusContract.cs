using System.Text.Json.Serialization;

namespace Laneforge.Contracts.Tasks.Models;

public enum TaskStatusContract
{
    [JsonStringEnumMemberName("backlog")] Backlog,
    [JsonStringEnumMemberName("todo")] Todo,
    [JsonStringEnumMemberName("in-progress")] InProgress,
    [JsonStringEnumMemberName("review")] Review,
    [JsonStringEnumMemberName("done")] Done,
    [JsonStringEnumMemberName("cancelled")] Cancelled
}
